// DSC TLink - a communications library for DSC Powerseries NEO alarm panels
// Copyright (C) 2024 Brian Humlicek
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <https://www.gnu.org/licenses/>.

using DSC.TLink.Extensions;
using DSC.TLink.ITv2.Encryption;
using DSC.TLink.ITv2.Enumerations;
using DSC.TLink.ITv2.Messages;
using Microsoft.Extensions.Logging;
using System.IO.Pipelines;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace DSC.TLink.ITv2;

/// <summary>
/// An ITv2 protocol session over TLink transport.
/// Manages session state, encryption, sequence numbers, and message routing.
/// 
/// Lifecycle:
///   var result = await ITv2Session.CreateAsync(pipe, settings, logger, ct);
///   if (result.IsSuccess)
///   {
///       var session = result.Value;
///       await foreach (var notification in session.GetNotificationsAsync(ct))
///           // handle notification
///   }
/// </summary>
internal sealed class ITv2Session : IITv2Session
{
    private readonly ITLinkTransport _transport;
    private readonly IConnectionSettingsProvider _settingsProvider;
    private readonly ILogger<ITv2Session> _logger;
    private readonly Channel<IMessageData> _notificationChannel;
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private readonly CancellationTokenSource _shutdownCts = new();

    // Pending receivers for outbound messages awaiting responses. Senders add to it while the receive pump
    // matches and cleans it up, so every access takes _pendingReceiversLock (never held across an await).
    private readonly List<IMessageReceiver> _pendingReceivers = new();
    private readonly object _pendingReceiversLock = new();

    // Sequence state
    private byte _localSequence = 1;
    private byte _remoteSequence = 0;
    private byte _commandSequence = 0;

    // Encryption state
    private EncryptionHandler? _encryption;
    private ConnectionSettings? _connectionSettings;

    // Logging scope — set once SessionId is known, covers the rest of the session lifetime
    private IDisposable? _sessionScope;

    // Session readiness — panels blast buffered messages on connect;
    // we ack them but discard notifications until the burst subsides.
    private readonly TaskCompletionSource _sessionReady = new();
    private Timer? _readyTimer;

    // Command words of undecoded panel notifications already logged at Information on this session.
    // Only touched by the receive pump.
    private readonly HashSet<ITv2Command> _reportedUndecodedCommands = new();

    // Set once by the first DisposeAsync or AbandonAsync; later calls return at once.
    private int _disposed;

    private ITv2Session(
        ITLinkTransport transport,
        IConnectionSettingsProvider settingsProvider,
        ILogger<ITv2Session> logger)
    {
        _transport = transport ?? throw new ArgumentNullException(nameof(transport));
        _settingsProvider = settingsProvider ?? throw new ArgumentNullException(nameof(settingsProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _notificationChannel = Channel.CreateUnbounded<IMessageData>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = true
        });

        _readyTimer = new Timer(_ =>
        {
            _logger.LogInformation("Session ready — initial message burst complete");
            _sessionReady.TrySetResult();
            _readyTimer?.Dispose();
            _readyTimer = null;
        });
    }

    public string SessionId { get; private set; } = string.Empty;

    #region Factory + Handshake

    /// <summary>
    /// Establish a new ITv2 session by performing the handshake sequence.
    /// Returns a connected session or a failure result.
    /// </summary>
    public static async Task<Result<ITv2Session>> CreateAsync(
        IDuplexPipe pipe,
        IConnectionSettingsProvider settingsProvider,
        ILoggerFactory loggerFactory,
        CancellationToken ct = default)
    {
        var transport = new TLinkTransport(pipe, loggerFactory.CreateLogger<TLinkTransport>());
        var session = new ITv2Session(transport, settingsProvider, loggerFactory.CreateLogger<ITv2Session>());

        var handshakeResult = await session.PerformHandshakeAsync(ct);
        if (handshakeResult.IsFailure)
            return Result<ITv2Session>.Fail(handshakeResult.Error!.Value);

        session._logger.LogInformation("Session connected successfully");

        _ = session.ReceivePumpAsync();
        _ = session.HeartbeatLoopAsync();

        return session;
    }

    private async Task<Result> PerformHandshakeAsync(CancellationToken ct)
    {
        try
        {
            return await DoHandshakeAsync(ct);
        }
        catch (OperationCanceledException)
        {
            return Result.Fail(TLinkErrorCode.Cancelled, "Handshake was cancelled");
        }
        catch (Exception ex)
        {
            return Result.Fail(TLinkErrorCode.PacketParseError, $"Handshake failed: {ex.Message}");
        }
    }

    private async Task<Result> DoHandshakeAsync(CancellationToken ct)
    {
        async Task AckInboundCommandAsync(byte commandSequence, byte remoteSenderSeq)
        {
            var response = new CommandResponse { CommandSequence = commandSequence };
            await SendPacketAsync(new ITv2Packet(_localSequence, remoteSenderSeq, response), ct);
        }

        // Send an outbound command and complete the transaction (receive CommandResponse + send SimpleAck).
        async Task SendCommandAsync(ICommandMessage message)
        {
            message.CommandSequence = GetNextCommandSequence();
            var senderSeq = GetNextLocalSequence();
            await SendPacketAsync(new ITv2Packet(senderSeq, _remoteSequence, (IMessageData)message), ct);

            // Receive CommandResponse
            var responsePacket = await ReceivePacketAsync(ct);
            // Send SimpleAck to close the transaction
            await SendSimpleAckAsync(responsePacket.SenderSequence, ct);
        }

        // Steps 1-3: Panel → Us: OpenSession command transaction
        // 1. Receive OpenSession
        var initialPacket = await ReceivePacketAsync(ct);

        SessionId = System.Text.Encoding.UTF8.GetString(_transport.DefaultHeader.Span);
        _sessionScope = _logger.BeginScope(ITv2ConnectionHandler.CreateLogScope(SessionId));
        _logger.LogInformation("Connection from Integration Identification Number {SessionId}", SessionId);
        OpenSession openSession = initialPacket.Message.As<OpenSession>();

        // Resolve per-connection settings now that we know the session ID and encryption type
        _connectionSettings = _settingsProvider.ResolveConnection(SessionId, openSession.EncryptionType);
        if (_connectionSettings == null)
            return Result.Fail(TLinkErrorCode.ConfigurationError,
                $"No valid connection settings for session {SessionId}");

        if (!_connectionSettings.HasEncryptionKey(openSession.EncryptionType))
            return Result.Fail(TLinkErrorCode.ConfigurationError,
                $"Session {SessionId} requires {openSession.EncryptionType} encryption but the access code is not configured");

        _commandSequence = openSession.CommandSequence;

        _logger.LogInformation("Handshake: OpenSession with encryption type {Type}", openSession.EncryptionType);
        // 2. Send CommandResponse
        await AckInboundCommandAsync(openSession.CommandSequence, initialPacket.SenderSequence);
        // 3. Receive SimpleAck
        await ReceivePacketAsync(ct);

        // Steps 4-6: Us → Panel: Echo OpenSession command transaction
        await SendCommandAsync(openSession);

        // Initialize encryption handler (not yet active on the wire)
        SetEncryptionHandler(openSession.EncryptionType);

        // Steps 7-9: Panel → Us: RequestAccess command transaction
        // 7. Receive RequestAccess
        var requestAccessPacket = await ReceivePacketAsync(ct);
        RequestAccess requestAccess = requestAccessPacket.Message.As<RequestAccess>();

        _logger.LogInformation("Handshake: RequestAccess received");

        // Configure outbound encryption IMMEDIATELY — step 8 is encrypted
        _encryption!.ConfigureOutboundEncryption(requestAccess.Initializer);

        // 8. Send CommandResponse (encrypted — first encrypted message)
        await AckInboundCommandAsync(requestAccess.CommandSequence, requestAccessPacket.SenderSequence);
        // 9. Receive SimpleAck
        await ReceivePacketAsync(ct);

        // Steps 10-12: Us → Panel: RequestAccess command transaction
        var ourRequestAccess = new RequestAccess { Initializer = _encryption.ConfigureInboundEncryption() };
        await SendCommandAsync(ourRequestAccess);

        _logger.LogInformation("Handshake complete, encryption active");
        return Result.Ok();
    }

    #endregion

    #region Public API

    public async Task<Result<IMessageData>> SendAsync(IMessageData message, CancellationToken ct = default)
    {
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, _shutdownCts.Token);
        await _sessionReady.Task.WaitAsync(linkedCts.Token);
        return await SendMessageAsync(message, linkedCts.Token);
    }

    public async Task<Result<IMessageData>> SendGuardedAsync(IMessageData message, Func<bool> mayStillSend, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(mayStillSend);
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, _shutdownCts.Token);
        await _sessionReady.Task.WaitAsync(linkedCts.Token);
        return await SendMessageAsync(message, linkedCts.Token, mayStillSend);
    }

    public async IAsyncEnumerable<IMessageData> GetNotificationsAsync(
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, _shutdownCts.Token);
        await foreach (var notification in _notificationChannel.Reader.ReadAllAsync(linkedCts.Token))
        {
            yield return notification;
        }
    }

    #endregion

    #region Receive Pump

    private async Task ReceivePumpAsync()
    {
        var ct = _shutdownCts.Token;
        try
        {
            _readyTimer!.Change(TimeSpan.FromSeconds(2), Timeout.InfiniteTimeSpan);

            await foreach (var tlinkResult in _transport.ReadAllAsync(ct))
            {
                _readyTimer?.Change(TimeSpan.FromSeconds(2), Timeout.InfiniteTimeSpan);

                if (tlinkResult.IsFailure)
                {
                    _logger.LogWarning("TLink error: {Error}", tlinkResult.Error);
                    continue;
                }

                var packetResult = ParseITv2Packet(tlinkResult.Value.Payload);
                if (packetResult.IsFailure)
                {
                    _logger.LogWarning("ITv2 parse error: {Error}", packetResult.Error);
                    continue;
                }

                var packet = packetResult.Value;
                _remoteSequence = packet.SenderSequence;

                if (packet.Message is not SimpleAck)
                {
                    // Every non-ack inbound message gets an ack
                    // (We don't support inbound command transactions that would need a CommandResponse)
                    await SendSimpleAckAsync(packet.SenderSequence, ct);
                }

                if (packet.Message is ConnectionEndSession)
                {
                    _logger.LogInformation("Received END_SESSION from panel, shutting down");
                    _shutdownCts.Cancel();
                    break;
                }

                if (RouteToPendingReceiver(receiver => receiver.TryReceive(packet)))
                    continue;

                // Discard unsolicited notifications during the initial message burst, except trouble details
                if (!_sessionReady.Task.IsCompleted)
                {
                    if (packet.Message is not SimpleAck)
                    {
                        LogUndecodedNotifications(packet.Message);
                        LogConnectBurstArmDisarm(packet.Message);
                        if (!await PassOnConnectBurstTroublesAsync(packet.Message, ct))
                            _logger.LogDebug("Discarding pre-ready notification: {MessageType}", packet.Message.GetType().Name);
                    }
                    continue;
                }

                // Session is ready — publish as notification(s)
                await PublishNotificationsAsync(packet, ct);
            }

            _logger.LogInformation("Transport completed");
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            _logger.LogInformation("Receive pump cancelled");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fatal error in receive pump");
        }
        finally
        {
            // TryComplete: DisposeAsync may have completed the channel already.
            _notificationChannel.Writer.TryComplete();
        }
    }

    /// <summary>
    /// Publish an inbound message (or expanded multi-message sub-messages) as notifications.
    /// Embedded command responses are routed to pending receivers instead of published.
    /// </summary>
    private async Task PublishNotificationsAsync(ITv2Packet packet, CancellationToken ct)
    {
        if (packet.Message is MultipleMessagePacket multiMsg)
        {
            _logger.LogDebug("Expanding MultipleMessagePacket: {Count} sub-messages", multiMsg.Messages.Length);

            foreach (var subMessage in multiMsg.Messages)
            {
                if (RouteToPendingReceiver(r => r.TryReceiveSubMessage(subMessage)))
                {
                    _logger.LogDebug("Routed sub-message to pending receiver: {MessageType}", subMessage.GetType().Name);
                    continue;
                }

                LogUndecodedNotification(subMessage);
                _logger.LogDebug("Publishing notification: {MessageType}", subMessage.GetType().Name);
                await _notificationChannel.Writer.WriteAsync(subMessage, ct);
            }
        }
        else
        {
            LogUndecodedNotification(packet.Message);
            _logger.LogDebug("Publishing notification: {MessageType}", packet.Message.GetType().Name);
            await _notificationChannel.Writer.WriteAsync(packet.Message, ct);
        }
    }

    /// <summary>
    /// Passes the trouble detail notifications (<see cref="TroubleDetailNotification"/>) of the initial burst on, marked
    /// <see cref="TroubleDetailNotification.ReceivedInConnectBurst"/>, so the set of active troubles can follow them;
    /// the rest of the burst is still discarded (for example a buffered keypad alarm must not be reported as new).
    /// Returns true when the whole message was passed on, false when it, or part of it, is to be discarded.
    /// </summary>
    private async Task<bool> PassOnConnectBurstTroublesAsync(IMessageData message, CancellationToken ct)
    {
        if (message is TroubleDetailNotification trouble)
        {
            trouble.ReceivedInConnectBurst = true;
            _logger.LogDebug("Passing on a pre-ready notification: {MessageType}", message.GetType().Name);
            await _notificationChannel.Writer.WriteAsync(trouble, ct);
            return true;
        }

        if (message is not MultipleMessagePacket multiMsg)
            return false;

        var troubles = multiMsg.Messages.OfType<TroubleDetailNotification>().ToList();
        foreach (var subMessage in troubles)
        {
            subMessage.ReceivedInConnectBurst = true;
            _logger.LogDebug("Passing on a pre-ready notification: {MessageType}", subMessage.GetType().Name);
            await _notificationChannel.Writer.WriteAsync(subMessage, ct);
        }
        return troubles.Count > 0 && troubles.Count == multiMsg.Messages.Length;
    }

    /// <summary>
    /// An arm or disarm notification of the initial burst tells the state the panel is in, not something that just
    /// happened. It is discarded with the rest of the burst, so it is never reported as an arm or disarm event, and
    /// logged at Information so the log of a reconnect shows what the panel sent.
    /// </summary>
    private void LogConnectBurstArmDisarm(IMessageData message)
    {
        if (message is MultipleMessagePacket multiMsg)
        {
            foreach (var subMessage in multiMsg.Messages)
                LogConnectBurstArmDisarm(subMessage);
        }
        else if (message is NotificationArmDisarm armDisarm)
        {
            _logger.LogInformation(
                "Arm/disarm notification in the initial burst, not reported as an event: Partition {Partition} {ArmMode} via {Method} by user {UserId}",
                armDisarm.Partition, armDisarm.ArmMode, armDisarm.Method, armDisarm.UserId);
        }
    }

    private void LogUndecodedNotifications(IMessageData message)
    {
        if (message is MultipleMessagePacket multiMsg)
        {
            foreach (var subMessage in multiMsg.Messages)
                LogUndecodedNotification(subMessage);
        }
        else
        {
            LogUndecodedNotification(message);
        }
    }

    /// <summary>
    /// Logs a panel notification that NeoHub cannot decode (it arrived as <see cref="DefaultMessage"/> and was not
    /// the answer to a request): at Information once per command word per session, with its payload length, and
    /// at Debug every time, with the payload in hex. This shows what the panel sends, for example when a trouble
    /// occurs, without a Debug log level. The payload comes from the panel; for command words that may carry an
    /// access code (<see cref="MayCarrySecret"/>) only its length is logged.
    /// </summary>
    private void LogUndecodedNotification(IMessageData message)
    {
        if (message is not DefaultMessage undecoded)
            return;

        var command = undecoded.Command;
        var name = Enum.IsDefined(command) ? command.ToString() : "unknown command";
        var word = (ushort)command;

        if (_reportedUndecodedCommands.Add(command))
            _logger.LogInformation(
                "Undecoded panel notification {Command} (0x{CommandWord:X4}), {Length} payload bytes; later ones with this command word are logged at Debug only",
                name, word, undecoded.Data.Length);

        if (MayCarrySecret(name))
        {
            _logger.LogDebug("Undecoded panel notification {Command} (0x{CommandWord:X4}): payload of {Length} bytes not logged (access code command)",
                name, word, undecoded.Data.Length);
            return;
        }

        _logger.LogDebug("Undecoded panel notification {Command} (0x{CommandWord:X4}) payload: {Payload}{Detail}",
            name, word, new HexBytes(undecoded.Data),
            undecoded.DeserializationError is null ? "" : $" ({undecoded.DeserializationError})");
    }

    /// <summary>
    /// Parts of command word names whose payload may hold an access code or key material: access and user code
    /// reads, writes and notifications; the request-access handshake; commands that carry a code to the panel
    /// (access level and configuration entry, arm and disarm control); installer section reads and writes
    /// (installer and master codes); virtual keypad keys and display; and the wrapper commands that can carry any
    /// of these. Their undecoded payload is not dumped.
    /// </summary>
    private static readonly string[] SecretCommandNameParts =
    {
        "Access_Code",
        "User_Code",
        "Request_Access",
        "AccessLevel_Enter",
        "Configuration_Enter",
        "Installers_Section",
        "Partition_Arm_Control",
        "Partition_Disarm_Control",
        "VirtualKeypad_",
        "Connection_Pass_Through",
        "Connection_Encapsulated_Command",
    };

    private static bool MayCarrySecret(string commandName) =>
        SecretCommandNameParts.Any(part => commandName.Contains(part, StringComparison.Ordinal));

    /// <summary>Offers an inbound message to the pending receivers; on a match, drops the completed ones.</summary>
    private bool RouteToPendingReceiver(Func<IMessageReceiver, bool> tryReceive)
    {
        lock (_pendingReceiversLock)
        {
            if (!_pendingReceivers.Any(tryReceive))
                return false;
            _pendingReceivers.RemoveAll(r => r.IsCompleted);
            return true;
        }
    }

    #endregion

    #region Send/Receive Primitives

    /// <summary>
    /// Send a message and wait for the transaction to complete.
    /// For notifications: waits for SimpleAck, returns null.
    /// For commands: waits for command response (sync or async), returns the response.
    /// 
    /// The send lock protects only the send operation, not the response await.
    /// This allows the receive pump to process other messages while we wait.
    /// </summary>
    private async Task<Result<IMessageData>> SendMessageAsync(IMessageData message, CancellationToken ct, Func<bool>? mayStillSend = null)
    {
        IMessageReceiver receiver;

        // Lock only protects building/sending the packet and registering the receiver.
        // The response await happens outside the lock.
        await _sendLock.WaitAsync(ct);
        try
        {
            // Last check before anything is written (and before a sequence number is used).
            if (mayStillSend is not null && !mayStillSend())
            {
                _logger.LogDebug("TX of {MessageType} refused by its send condition; nothing sent", message.GetType().Name);
                return Result<IMessageData>.Fail(TLinkErrorCode.Cancelled, IITv2Session.SendRefusedMessage);
            }

            var senderSeq = GetNextLocalSequence();

            if (message is CommandRequestMessage cmdReq)
            {
                var cmdSeq = GetNextCommandSequence();
                cmdReq.CommandSequence = cmdSeq;
                var requestCommand = cmdReq.Request.Command;
                receiver = new CommandRequestReceiver(senderSeq, cmdSeq, requestCommand,
                    MessageFactory.GetMessageType(requestCommand),
                    msg => _notificationChannel.Writer.TryWrite(msg));
            }
            else if (message is ICommandMessage cmd)
            {
                var cmdSeq = GetNextCommandSequence();
                cmd.CommandSequence = cmdSeq;
                receiver = MessageReceiver.CreateCommandReceiver(senderSeq, cmdSeq, cmd.Command);
            }
            else
            {
                receiver = MessageReceiver.CreateNotificationReceiver(senderSeq);
            }

            lock (_pendingReceiversLock)
                _pendingReceivers.Add(receiver);

            var packet = new ITv2Packet(senderSeq, _remoteSequence, message);
            var sendResult = await SendPacketAsync(packet, ct);

            if (sendResult.IsFailure)
            {
                receiver.Dispose();
                lock (_pendingReceiversLock)
                    _pendingReceivers.Remove(receiver);
                return Result<IMessageData>.Fail(sendResult.Error!.Value);
            }
        }
        finally
        {
            _sendLock.Release();
        }

        // Await response outside the lock so heartbeats and other sends aren't blocked
        var response = await receiver.Result(ct);
        return Result<IMessageData>.Ok(response ?? message);
    }

    private async Task<Result> SendPacketAsync(ITv2Packet packet, CancellationToken ct)
    {
        var plaintext = SerializePacket(packet);

        _logger.LogDebug("TX [{SenderSeq}→{ReceiverSeq}] {MessageType}",
            packet.SenderSequence, packet.ReceiverSequence, packet.Message.GetType().Name);
        _logger.LogTrace("TX bytes: {Bytes}", new HexBytes(plaintext));

        var encoded = _encryption?.HandleOutboundData(plaintext) ?? plaintext;
        return await _transport.SendAsync(encoded, ct);
    }

    private async Task SendSimpleAckAsync(byte remoteSenderSeq, CancellationToken ct)
    {
        var ack = new ITv2Packet(_localSequence, remoteSenderSeq, new SimpleAck());
        await SendPacketAsync(ack, ct);
    }

    private async Task<ITv2Packet> ReceivePacketAsync(CancellationToken ct)
    {
        while (true)
        {
            var tlinkResult = await _transport.ReadMessageAsync(ct);
            if (tlinkResult.IsFailure)
                throw new InvalidOperationException($"Transport error during handshake: {tlinkResult.Error}");

            var packetResult = ParseITv2Packet(tlinkResult.Value.Payload);
            if (packetResult.IsSuccess)
            {
                _remoteSequence = packetResult.Value.SenderSequence;
                return packetResult.Value;
            }

            _logger.LogWarning("ITv2 parse error: {Error}", packetResult.Error);
        }
    }

    #endregion

    #region Serialization

    private byte[] SerializePacket(ITv2Packet packet)
    {
        var bytes = new List<byte>
        ([
            packet.SenderSequence,
            packet.ReceiverSequence,
            ..packet.Message.Serialize()
        ]);

        ITv2Framing.AddFraming(bytes);
        return bytes.ToArray();
    }

    private Result<ITv2Packet> ParseITv2Packet(ReadOnlyMemory<byte> payload)
    {
        try
        {
            var decrypted = _encryption?.HandleInboundData(payload.ToArray()) ?? payload.ToArray();
            var span = new ReadOnlySpan<byte>(decrypted);
            _logger.LogTrace("RX bytes: {Bytes}", new HexBytes(decrypted));
            ITv2Framing.RemoveFraming(ref span);

            byte senderSeq = span.PopByte();
            byte receiverSeq = span.PopByte();
            var message = MessageFactory.DeserializeMessage(span);

            _logger.LogDebug("RX [{SenderSeq}→{ReceiverSeq}] {MessageType}",
                senderSeq, receiverSeq, message.GetType().Name);

            if (_logger.IsEnabled(LogLevel.Debug) && message is not SimpleAck)
                _logger.LogDebug("RX detail: {Message}", new MessageLog(message));

            return new ITv2Packet(senderSeq, receiverSeq, message);
        }
        catch (Exception ex)
        {
            var detail = ex is TypeInitializationException { InnerException: { } inner }
                ? $"{ex.Message} → {inner.Message}"
                : ex.Message;

            return Result<ITv2Packet>.Fail(
                TLinkErrorCode.PacketParseError,
                $"Failed to parse ITv2 packet: {detail}");
        }
    }

    #endregion

    #region State Management

    private byte GetNextLocalSequence() => ++_localSequence;
    private byte GetNextCommandSequence() => ++_commandSequence;

    private void SetEncryptionHandler(EncryptionType type)
    {
        if (_encryption is not null)
            throw new InvalidOperationException("Encryption already initialized");

        _encryption = type switch
        {
            EncryptionType.Type1 => new Type1EncryptionHandler(_connectionSettings!),
            EncryptionType.Type2 => new Type2EncryptionHandler(_connectionSettings!),
            _ => throw new NotSupportedException($"Unsupported encryption type: {type}")
        };

        _logger.LogInformation("Encryption handler initialized: {Type}", type);
    }

    #endregion

    #region Heartbeat

    private async Task HeartbeatLoopAsync()
    {
        var ct = _shutdownCts.Token;
        try
        {
            await _sessionReady.Task.WaitAsync(ct);

            while (!ct.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(100), ct);
                await SendAsync(new ConnectionPoll(), ct);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            _logger.LogInformation("Heartbeat loop cancelled");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in heartbeat loop");
        }
    }

    #endregion

    #region Disposal

    public ValueTask DisposeAsync() => DisposeCoreAsync(sendEndSession: true);

    public ValueTask AbandonAsync() => DisposeCoreAsync(sendEndSession: false);

    private async ValueTask DisposeCoreAsync(bool sendEndSession)
    {
        // Idempotent: the connection handler disposes the session when its loop ends, also after the session
        // manager or the UI has already disposed or abandoned it.
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        if (!sendEndSession)
            _logger.LogInformation("Closing the connection without END_SESSION (replaced by a newer connection)");
        else if (_sessionReady.Task.IsCompletedSuccessfully)
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                var senderSeq = GetNextLocalSequence();
                var packet = new ITv2Packet(senderSeq, _remoteSequence, new ConnectionEndSession());
                await SendPacketAsync(packet, cts.Token);
                _logger.LogInformation("END_SESSION sent");
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Failed to send END_SESSION (transport may already be closed)");
            }
        }

        _shutdownCts.Cancel();

        _readyTimer?.Dispose();
        _notificationChannel.Writer.TryComplete();

        lock (_pendingReceiversLock)
        {
            foreach (var receiver in _pendingReceivers)
                receiver.Dispose();
            _pendingReceivers.Clear();
        }

        // _sendLock and _shutdownCts are not disposed: neither holds a timer or wait handle here, and a send that
        // reaches a closed session (a command racing a takeover or a disconnect) then fails with a cancellation
        // instead of an ObjectDisposedException.
        _encryption?.Dispose();
        _sessionScope?.Dispose();

        await _transport.DisposeAsync();
    }

    #endregion
}

