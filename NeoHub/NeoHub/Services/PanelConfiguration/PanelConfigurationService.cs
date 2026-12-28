using DSC.TLink.ITv2.Enumerations;
using DSC.TLink.ITv2.MediatR;
using DSC.TLink.ITv2.Messages;
using MediatR;

namespace NeoHub.Services.PanelConfiguration;

public class PanelConfigurationService : IPanelConfigurationService
{
    private readonly IMediator _mediator;
    private readonly IPanelStateService _panelState;
    private readonly ILogger<PanelConfigurationService> _logger;

    public PanelConfigurationService(
        IMediator mediator,
        IPanelStateService panelState,
        ILogger<PanelConfigurationService> logger)
    {
        _mediator = mediator;
        _panelState = panelState;
        _logger = logger;
    }

    public async Task<SectionResult> ReadAllAsync(string sessionId, string installerCode, CancellationToken ct)
    {
        var session = _panelState.GetSession(sessionId);
        if (session == null)
            return new(false, "Session not found");

        await session.ConfigLock.WaitAsync(ct);
        try
        {
            return await ExecuteInConfigModeAsync(sessionId, installerCode, readWrite: false, async () =>
            {
                await ReadSectionsAsync(sessionId, CreateReadDelegate(sessionId), ct);
                return ReferenceEquals(_panelState.GetSession(sessionId), session)
                    ? new SectionResult(true)
                    : new SectionResult(false, "The connection to the panel ended");
            }, AnswerTimeout, ct);
        }
        catch (TimeoutException ex)
        {
            return new(false, ex.Message);
        }
        finally
        {
            session.ConfigLock.Release();
        }
    }

    public async Task ReadSectionsAsync(string sessionId, SendSectionRead send, CancellationToken ct)
    {
        var session = _panelState.GetSession(sessionId);
        if (session == null) return;

        var capabilities = new PanelCapabilities
        {
            MaxZones = session.MaxZones,
            MaxPartitions = session.MaxPartitions,
            MaxUsers = 0,
            MaxFOBs = 0,
            MaxProxTags = 0,
            MaxOutputs = 0,
        };
        var config = new PanelConfigurationState(capabilities);

        _logger.LogInformation("Reading panel configuration sections");

        foreach (var section in config.AllSections)
        {
            if (!section.IsSupported) continue;

            bool complete = true;
            try
            {
                await section.ReadAllAsync(async (request, token) =>
                {
                    var response = await send(request, token);
                    complete &= response?.SectionData is { } data
                        && data.Length >= Math.Max(1, (int)request.Count) * section.MinBytesPerItem;
                    return response;
                }, ct);
                _logger.LogDebug("Read {Section}", section.DisplayName);
            }
            // After a timeout the late answer could be taken for the answer to the next read: the whole read ends.
            catch (Exception ex) when (ex is not TimeoutException)
            {
                complete = false;
                _logger.LogError(ex, "Failed to read {Section}", section.DisplayName);
            }

            if (!complete)
            {
                config.UnreadSections.Add(section.DisplayName);
                _logger.LogWarning("Could not read all of {Section} from the panel", section.DisplayName);
            }
        }

        config.LastReadAt = DateTime.UtcNow;

        // Storing it would create a session for a panel that is gone, with blank values that the next connect goes by.
        if (!ReferenceEquals(_panelState.GetSession(sessionId), session))
        {
            _logger.LogWarning("The connection to the panel ended while its configuration was read");
            return;
        }

        _panelState.UpdateSession(sessionId, s => s.Configuration = config);
        _logger.LogInformation("Panel configuration read complete");
    }

    /// <summary>
    /// Longest wait for the answer to one command of the pages. The TLink receivers have no timeout of their own, so an
    /// unanswered command would hold the config lock, and the panel in programming mode, until it reconnects.
    /// </summary>
    internal TimeSpan AnswerTimeout { get; init; } = PanelCommandService.PanelAnswerTimeout;

    /// <summary>Longest wait of a save for another operation, for example a connect-time read that got stuck.</summary>
    internal TimeSpan BusyTimeout { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>Null when the panel does not answer within <paramref name="limit"/>.</summary>
    private async Task<SessionResponse?> SendAsync(string sessionId, IMessageData message, TimeSpan limit, CancellationToken ct)
    {
        var command = new SessionCommand { SessionID = sessionId, MessageData = message };
        if (limit == Timeout.InfiniteTimeSpan)
            return await _mediator.Send(command, ct);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(limit);
        try
        {
            var response = await _mediator.Send(command, timeout.Token).WaitAsync(timeout.Token);
            // SessionMediator turns the cancellation into a failed response.
            if (response.Success || response.PanelResponseCode is not null || !timeout.IsCancellationRequested)
                return response;
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
        }

        ct.ThrowIfCancellationRequested();
        _logger.LogWarning("No answer from the panel to {Command} within {Seconds} s", message.GetType().Name, limit.TotalSeconds);
        return null;
    }

    public SendSectionRead CreateReadDelegate(string sessionId) =>
        async (request, token) =>
        {
            var session = _panelState.GetSession(sessionId);
            var response = await SendAsync(sessionId, request, AnswerTimeout, token);
            if (response is null)
            {
                if (session is not null) session.SectionReadGivenUp = true;
                throw new TimeoutException($"The panel did not answer within {AnswerTimeout.TotalSeconds:0} s");
            }

            var answer = response.Success ? response.MessageData as SectionReadResponse : null;
            if (answer is not null && session is { SectionReadGivenUp: true } && !answer.SectionAddress.SequenceEqual(request.SectionAddress))
                throw new TimeoutException("The panel answered an earlier read only now. Try again");
            return answer;
        };

    /// <summary>
    /// Enters config mode with the specified privilege, executes the operation,
    /// then always exits. Does NOT acquire the config lock.
    /// If the panel is already in programming mode, exits first to avoid "partition busy".
    /// </summary>
    public Task<SectionResult> ExecuteInConfigModeAsync(
        string sessionId,
        string installerCode,
        bool readWrite,
        Func<Task<SectionResult>> operation,
        CancellationToken ct)
        => ExecuteInConfigModeAsync(sessionId, installerCode, readWrite, operation, Timeout.InfiniteTimeSpan, ct);

    private async Task<SectionResult> ExecuteInConfigModeAsync(
        string sessionId,
        string installerCode,
        bool readWrite,
        Func<Task<SectionResult>> operation,
        TimeSpan answerTimeout,
        CancellationToken ct)
    {
        var session = _panelState.GetSession(sessionId);
        if (session == null)
            return new(false, "Session not found");

        // If panel is already in programming mode, exit first to avoid "partition busy"
        if (session.IsInProgrammingMode)
        {
            _logger.LogDebug("Panel already in programming mode, exiting first");
            await ExitConfigModeAsync(sessionId, answerTimeout, ct);
        }

        var enterResult = await EnterConfigModeAsync(sessionId, installerCode, readWrite, answerTimeout, ct);
        if (!enterResult.Success)
            return enterResult;

        try
        {
            return await operation();
        }
        finally
        {
            await ExitConfigModeAsync(sessionId, answerTimeout, ct);
        }
    }

    public async Task<SectionResult> WriteInConfigModeAsync(
        string sessionId, PanelConfigurationState config, string installerCode,
        Func<Task<SectionResult>> operation, CancellationToken ct)
    {
        var session = _panelState.GetSession(sessionId);
        if (session == null)
            return new(false, "Session not found");

        var closed = new SectionResult(false, "The window was closed before the panel was ready, so nothing was written");
        try
        {
            if (!await session.ConfigLock.WaitAsync(BusyTimeout, ct))
                return new(false, "NeoHub is still busy with the panel, so nothing was written. Try again later");
        }
        catch (OperationCanceledException)
        {
            return closed;
        }

        try
        {
            // The semaphore may still grant the lock when it is released at the moment of the cancellation.
            if (ct.IsCancellationRequested)
                return closed;
            if (!ReferenceEquals(_panelState.GetSession(sessionId)?.Configuration, config))
                return new(false, "The configuration was read again since this window was opened. Close it and open it again");
            if (config.NotFromPanel is { } reason)
                return new(false, $"{reason}. Read the panel again first");

            // Without ct: what has been started goes on to the end, and config mode is always left.
            return await ExecuteInConfigModeAsync(sessionId, installerCode, readWrite: true,
                () => ct.IsCancellationRequested ? Task.FromResult(closed) : operation(), AnswerTimeout, CancellationToken.None);
        }
        catch (UnconfirmedWriteException ex)
        {
            config.NotFromPanel = ex.Message;
            return new(false, ex.Message);
        }
        catch (TimeoutException ex)
        {
            return new(false, ex.Message);
        }
        finally
        {
            session.ConfigLock.Release();
        }
    }

    private async Task<SectionResult> EnterConfigModeAsync(
        string sessionId, string installerCode, bool readWrite, TimeSpan answerTimeout, CancellationToken ct)
    {
        try
        {
            var response = await SendAsync(sessionId, new ConfigurationEnter
            {
                Partition = 1,
                ProgrammingMode = ProgrammingMode.InstallersProgramming,
                AccessCode = installerCode,
                ReadWrite = readWrite
                    ? ConfigurationEnter.ReadWriteAccessEnum.ReadWriteMode
                    : ConfigurationEnter.ReadWriteAccessEnum.ReadOnlyMode
            }, answerTimeout, ct);

            if (response is null)
            {
                // The panel may have entered it all the same.
                await ExitConfigModeAsync(sessionId, answerTimeout, ct);
                return new(false, $"The panel did not answer within {answerTimeout.TotalSeconds:0} s");
            }

            if (!response.Success)
            {
                _logger.LogWarning("Failed to enter config mode: {Error}", response.ErrorMessage);
                return new(false, response.ErrorMessage ?? "Failed to enter config mode");
            }

            _logger.LogDebug("Entered installer config mode ({Mode})", readWrite ? "read-write" : "read-only");
            return new(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error entering config mode");
            return new(false, ex.Message);
        }
    }

    private async Task ExitConfigModeAsync(string sessionId, TimeSpan answerTimeout, CancellationToken ct)
    {
        try
        {
            if (await SendAsync(sessionId, new ConfigurationExit(), answerTimeout, ct) is not null)
                _logger.LogDebug("Exited config mode");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to exit config mode");
        }
    }

    public SendSectionWrite CreateWriteDelegate(string sessionId) =>
        async (request, token) =>
        {
            var response = await SendAsync(sessionId, request, AnswerTimeout, token);

            if (response?.PanelNack is not null)
                return new SectionResult(false, $"Refused by the panel interface (NACK: {response.PanelNack})");
            if (response is { Success: true })
                return new SectionResult(true);
            if (response is { PanelResponseCode: not null } or { NotSent: true })
                return new SectionResult(false, response.ErrorMessage ?? "Write failed");

            // No answer, or the connection ended: the panel may have the new value or the old one.
            throw new UnconfirmedWriteException(
                $"The panel did not confirm the change of section [{request.SectionAddress[0]:D3}], so the values shown here may be wrong");
        };
}
