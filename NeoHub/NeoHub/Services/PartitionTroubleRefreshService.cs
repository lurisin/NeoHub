using DSC.TLink.ITv2;
using DSC.TLink.ITv2.MediatR;
using DSC.TLink.ITv2.Messages;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NeoHub.Services.Models;
using NeoHub.Services.Settings;

namespace NeoHub.Services
{
    /// <summary>
    /// Keeps <see cref="PartitionState.TroublesPresent"/> current while a panel is connected, together with the
    /// siren and alarm memory bits of the same read.
    ///
    /// The flag is otherwise only read by the status pull when the session connects. For each connected
    /// session, once that pull has finished (<see cref="SessionState.IsInitialized"/>), this service re-reads
    /// <see cref="ModulePartitionStatus"/> for the session's partitions every
    /// <see cref="ConnectionSettings.TroubleRefreshIntervalSeconds"/> seconds (0 = off, at least
    /// <see cref="ConnectionSettings.MinimumTroubleRefreshIntervalSeconds"/> otherwise) and applies only three bits of
    /// PartitionStatus2 (TroublesPresent, AudibleBellSiren, AlarmsInMemory), through
    /// <see cref="PartitionConditionsService"/> (which also keeps the trouble types). Status, IsReady and
    /// the exit delay fields are never changed here. A partition is announced only when what clients see of it
    /// changed, so a read that finds no change sends nothing to clients.
    ///
    /// After an arm command is rejected with response code 1 (not ready to arm), the rejected partition is also
    /// read shortly afterwards (<see cref="ImmediateRefreshDelay"/>), in the background, so the command's result
    /// is not delayed. That read is skipped when the interval is 0, and is dropped if the partition is being
    /// read at that moment. If a command is waiting for the panel when it is due, it is tried again every
    /// <see cref="ImmediateRefreshDelay"/> until the command has finished.
    ///
    /// When a restored trouble detail leaves the set of active troubles empty
    /// (<see cref="PartitionConditionsService.TroubleRereadRequested"/>), every partition of the session is read once
    /// more <see cref="ExtraReadDelay"/> later, with the same rules as that re-read (skipped when the interval is 0,
    /// kept while a command waits). One requested before the session's refresh has started (at the end of the connect
    /// pull, which has read the status by then) is kept and happens when it starts.
    ///
    /// Reads are sent one at a time per session, are skipped while a <see cref="IPanelCommandService"/> command,
    /// a configuration operation or installer programming is in progress on that session, and wait at most as
    /// long as <see cref="PanelCommandService"/> does for the panel. A failed read keeps the last value.
    /// </summary>
    public sealed class PartitionTroubleRefreshService : IHostedService, IDisposable
    {
        /// <summary>Longest time between two checks of the interval setting, so a change applies without a restart.</summary>
        private static readonly TimeSpan SettingsRecheckInterval = TimeSpan.FromSeconds(5);

        /// <summary>
        /// Pause between an arm rejection with code 1 and the re-read it triggers: the command's result goes out
        /// first, and the panel is not asked again in the same moment it rejected the command.
        /// </summary>
        internal static readonly TimeSpan ImmediateRefreshDelay = TimeSpan.FromMilliseconds(500);

        /// <summary>
        /// Pause between a restored trouble detail that left the set of active troubles empty and the extra read it
        /// triggers; a later one in the meantime moves the read. Not readonly so tests can lower it.
        /// </summary>
        internal static TimeSpan ExtraReadDelay = TimeSpan.FromSeconds(3);

        /// <summary>
        /// Shortest interval used: a setting from 1 to 9 s counts as this, so a read is not outstanding almost all
        /// the time (a read takes about half a second per partition) and commands rarely overlap one.
        /// Not readonly so tests can lower it.
        /// </summary>
        internal static int MinimumIntervalSeconds = ConnectionSettings.MinimumTroubleRefreshIntervalSeconds;

        private readonly IMediator _mediator;
        private readonly IPanelStateService _panelState;
        private readonly IPanelCommandService _commands;
        private readonly IITv2SessionManager _sessionManager;
        private readonly ISessionMonitor _sessionMonitor;
        private readonly IOptionsMonitor<PanelConnectionsSettings> _settings;
        private readonly ILogger<PartitionTroubleRefreshService> _logger;
        private readonly PartitionConditionsService _conditions;

        private readonly object _lock = new();
        private readonly Dictionary<string, SessionWorker> _workers = new();

        /// <summary>
        /// Extra reads requested before a session's worker existed (guarded by <see cref="_lock"/>): the session state
        /// they are for, and when they are due (Environment.TickCount64).
        /// </summary>
        private readonly Dictionary<string, (SessionState State, long DueAt)> _pendingExtraReads = new();
        private bool _stopped;

        /// <summary>
        /// With its own <see cref="PartitionConditionsService"/>: the reads are applied the same way, but no extra read
        /// follows a restored trouble detail (nothing else raises <see cref="PartitionConditionsService.TroubleRereadRequested"/>
        /// on that instance), and a siren that a read turns on or off does not change the partition's status.
        /// </summary>
        public PartitionTroubleRefreshService(
            IMediator mediator,
            IPanelStateService panelState,
            IPanelCommandService commands,
            IITv2SessionManager sessionManager,
            ISessionMonitor sessionMonitor,
            IOptionsMonitor<PanelConnectionsSettings> settings,
            ILogger<PartitionTroubleRefreshService> logger)
            : this(mediator, panelState, commands, sessionManager, sessionMonitor, settings, logger,
                new PartitionConditionsService(panelState, settings, NullLogger<PartitionConditionsService>.Instance))
        {
        }

        public PartitionTroubleRefreshService(
            IMediator mediator,
            IPanelStateService panelState,
            IPanelCommandService commands,
            IITv2SessionManager sessionManager,
            ISessionMonitor sessionMonitor,
            IOptionsMonitor<PanelConnectionsSettings> settings,
            ILogger<PartitionTroubleRefreshService> logger,
            PartitionConditionsService conditions)
        {
            _mediator = mediator;
            _panelState = panelState;
            _commands = commands;
            _sessionManager = sessionManager;
            _sessionMonitor = sessionMonitor;
            _settings = settings;
            _logger = logger;
            _conditions = conditions;

            _panelState.SessionStateChanged += OnSessionStateChanged;
            _sessionMonitor.SessionsChanged += OnSessionsChanged;
            _commands.ArmRejectedNotReady += OnArmRejectedNotReady;
            _conditions.TroubleRereadRequested += OnTroubleRereadRequested;
        }

        #region Lifecycle

        public Task StartAsync(CancellationToken cancellationToken)
        {
            // Sessions that finished their connect-time pull before this service was started.
            foreach (var (sessionId, session) in _panelState.GetAllSessions())
            {
                if (session.IsInitialized)
                    EnsureWorker(sessionId, session);
            }
            return Task.CompletedTask;
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            List<SessionWorker> workers;
            lock (_lock)
            {
                _stopped = true;
                workers = _workers.Values.ToList();
                _workers.Clear();
                _pendingExtraReads.Clear();
            }

            foreach (var worker in workers)
                worker.Cancel();

            try
            {
                await Task.WhenAll(workers.Select(w => w.Completion)).WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                // Host shutdown timeout; the workers have been cancelled and end on their own.
            }
        }

        public void Dispose()
        {
            _panelState.SessionStateChanged -= OnSessionStateChanged;
            _sessionMonitor.SessionsChanged -= OnSessionsChanged;
            _commands.ArmRejectedNotReady -= OnArmRejectedNotReady;
            _conditions.TroubleRereadRequested -= OnTroubleRereadRequested;

            lock (_lock)
            {
                _stopped = true;
                foreach (var worker in _workers.Values)
                    worker.Cancel();
                _workers.Clear();
                _pendingExtraReads.Clear();
            }
        }

        private void OnSessionStateChanged(object? sender, SessionStateChangedEventArgs e)
        {
            // IsInitialized is set when the connect-time configuration and status pull has finished.
            if (e.Session.IsInitialized)
                EnsureWorker(e.SessionId, e.Session);
        }

        private void OnSessionsChanged()
        {
            List<SessionWorker> stopped = new();
            lock (_lock)
            {
                var active = _sessionManager.GetActiveSessions().ToHashSet();
                foreach (var (sessionId, worker) in _workers.ToList())
                {
                    if (active.Contains(sessionId))
                        continue;
                    _workers.Remove(sessionId);
                    stopped.Add(worker);
                }
                foreach (var sessionId in _pendingExtraReads.Keys.Where(id => !active.Contains(id)).ToList())
                    _pendingExtraReads.Remove(sessionId);
            }

            foreach (var worker in stopped)
            {
                worker.Cancel();
                _logger.LogDebug("Trouble refresh stopped for session {SessionId}", worker.SessionId);
            }
        }

        private void OnArmRejectedNotReady(object? sender, ArmRejectedNotReadyEventArgs e)
        {
            SessionWorker? worker;
            lock (_lock)
                _workers.TryGetValue(e.SessionId ?? string.Empty, out worker);

            if (worker is null)
            {
                _logger.LogDebug("No trouble re-read after the arm rejection: session {SessionId} has no refresh running", e.SessionId);
                return;
            }

            if (GetIntervalSeconds(worker.SessionId) <= 0)
            {
                _logger.LogDebug("No trouble re-read after the arm rejection: trouble refresh is off");
                return;
            }

            if (_panelState.GetPartition(worker.SessionId, e.Partition) is null)
            {
                // Nothing to update, and a failed read of it would only keep the failure state set.
                _logger.LogDebug("No trouble re-read after the arm rejection: partition {Partition} is not known", e.Partition);
                return;
            }

            lock (worker.Gate)
            {
                if (worker.Reading == e.Partition)
                {
                    // Coalesced with the read already running for this partition.
                    _logger.LogDebug("Partition {Partition} trouble status is being read already", e.Partition);
                    return;
                }
                worker.Pending.Add(e.Partition);
            }

            _logger.LogDebug("Trouble re-read of partition {Partition} queued after an arm rejection with code 1", e.Partition);
            worker.Wake();
        }

        private void OnTroubleRereadRequested(object? sender, TroubleRereadRequestedEventArgs e)
        {
            if (GetIntervalSeconds(e.SessionId) <= 0)
            {
                _logger.LogDebug("No extra trouble read: trouble refresh is off");
                return;
            }

            var dueAt = Environment.TickCount64 + (long)ExtraReadDelay.TotalMilliseconds;
            SessionWorker? worker;
            lock (_lock)
            {
                if (!_workers.TryGetValue(e.SessionId, out worker))
                {
                    // The connect pull has read the status but not finished yet, so no worker runs: keep the request
                    // for the worker that starts when the pull is done (EnsureWorker), for this session state only.
                    if (_stopped || _panelState.GetSession(e.SessionId) is not SessionState state)
                    {
                        _logger.LogDebug("No extra trouble read: session {SessionId} has no state", e.SessionId);
                        return;
                    }
                    _pendingExtraReads[e.SessionId] = (state, dueAt);
                }
            }

            if (worker is null)
            {
                _logger.LogDebug("Extra trouble read of every partition in {Delay} s, once the trouble refresh of session {SessionId} starts",
                    ExtraReadDelay.TotalSeconds, e.SessionId);
                return;
            }

            worker.ScheduleExtraRead(dueAt);
            _logger.LogDebug("Extra trouble read of every partition in {Delay} s: no active trouble detail left", ExtraReadDelay.TotalSeconds);
            worker.Wake();
        }

        /// <summary>Starts the worker for a session whose connect-time pull has finished, once per session state.</summary>
        private void EnsureWorker(string sessionId, SessionState session)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
                return;

            SessionWorker? replaced = null;
            SessionWorker worker;
            lock (_lock)
            {
                if (_stopped)
                    return;

                if (_workers.TryGetValue(sessionId, out var existing) && ReferenceEquals(existing.State, session))
                    return;

                if (!_sessionManager.GetActiveSessions().Contains(sessionId))
                    return;

                replaced = existing;
                worker = new SessionWorker(sessionId, session);
                if (_pendingExtraReads.Remove(sessionId, out var pending) && ReferenceEquals(pending.State, session))
                {
                    // Not before the pull has released its configuration lock, which it does right after this.
                    worker.ScheduleExtraRead(Math.Max(pending.DueAt, Environment.TickCount64 + (long)ImmediateRefreshDelay.TotalMilliseconds));
                }
                _workers[sessionId] = worker;
                worker.Completion = Task.Run(() => RunAsync(worker));
            }

            replaced?.Cancel();
            _logger.LogDebug("Trouble refresh started for session {SessionId}", sessionId);
        }

        #endregion

        #region Worker loop

        private async Task RunAsync(SessionWorker worker)
        {
            var ct = worker.Token;
            long? nextRoundAt = null;   // Environment.TickCount64, so clock changes do not matter

            while (!ct.IsCancellationRequested)
            {
                try
                {
                    var intervalMs = GetIntervalSeconds(worker.SessionId) * 1000L;
                    var now = Environment.TickCount64;

                    if (intervalMs <= 0)
                    {
                        nextRoundAt = null;
                        worker.ClearPending();
                        worker.ScheduleExtraRead(null);
                    }
                    else if (nextRoundAt is null || nextRoundAt > now + intervalMs)
                        nextRoundAt = now + intervalMs;   // first round one interval after the connect-time pull

                    // The extra read after a restored trouble detail: every partition, through the pending re-reads.
                    var extraRead = intervalMs > 0 && worker.TakeExtraReadIfDue(now);
                    if (extraRead)
                        QueueAllPartitions(worker);

                    if (nextRoundAt is long due && now >= due)
                    {
                        await RunRoundAsync(worker, ct);
                        worker.LoopErrorReported = false;
                        nextRoundAt = Environment.TickCount64 + intervalMs;
                        continue;
                    }

                    var waitMs = nextRoundAt is long next
                        ? Math.Min(next - now, (long)SettingsRecheckInterval.TotalMilliseconds)
                        : (long)SettingsRecheckInterval.TotalMilliseconds;
                    if (worker.ExtraReadDueAt is long extraDue)
                        waitMs = Math.Min(waitMs, extraDue - now);
                    var retryPending = intervalMs > 0 && worker.HasPending();
                    if (retryPending)
                        waitMs = Math.Min(waitMs, (long)ImmediateRefreshDelay.TotalMilliseconds);
                    var woken = !extraRead
                        && await worker.Signal.WaitAsync(TimeSpan.FromMilliseconds(Math.Max(1, waitMs)), ct);
                    if (intervalMs > 0 && (woken || retryPending || extraRead))
                    {
                        // Re-read requested after an arm rejection, one that waited for a command to finish, or the
                        // extra read after a restored trouble detail; the periodic schedule is not moved. A wake-up
                        // with nothing pending only rescheduled the extra read.
                        if (woken && worker.HasPending())
                            await Task.Delay(ImmediateRefreshDelay, ct);
                        foreach (var partition in worker.TakePending())
                        {
                            if (!await RefreshPartitionAsync(worker, partition, ct))
                                break;
                        }
                    }
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    // Never let the loop die; try again after a pause. The first error is a Warning, so a
                    // persistent one is visible at the default level; then Debug until a round completes.
                    if (worker.LoopErrorReported)
                        _logger.LogDebug(ex, "Trouble refresh error for session {SessionId}", worker.SessionId);
                    else
                        _logger.LogWarning(ex, "Trouble refresh error for session {SessionId}; further errors are logged at Debug until a refresh round completes", worker.SessionId);
                    worker.LoopErrorReported = true;
                    try { await Task.Delay(SettingsRecheckInterval, ct); }
                    catch (OperationCanceledException) { break; }
                }
            }
        }

        /// <summary>Queues every partition of the session as a pending re-read.</summary>
        private void QueueAllPartitions(SessionWorker worker)
        {
            // GetPartitions returns a copy, taken safely while the connect pull adds partitions.
            var partitions = _panelState.GetPartitions(worker.SessionId).Keys.ToArray();

            lock (worker.Gate)
                worker.Pending.UnionWith(partitions);
        }

        private async Task RunRoundAsync(SessionWorker worker, CancellationToken ct)
        {
            var partitions = _panelState.GetPartitions(worker.SessionId).Keys.OrderBy(p => p).ToArray();

            lock (worker.Gate)
                worker.FailingPartitions.IntersectWith(partitions);   // forget partitions that are gone

            foreach (var partition in partitions)
            {
                ct.ThrowIfCancellationRequested();
                if (!await RefreshPartitionAsync(worker, partition, ct))
                {
                    // The panel did not answer; do not queue more requests behind it in this round.
                    _logger.LogDebug("Trouble refresh round ended early: no answer from the panel");
                    break;
                }
            }
        }

        /// <summary>Reads and applies one partition's trouble flag. Returns false when the panel did not answer in time.</summary>
        private async Task<bool> RefreshPartitionAsync(SessionWorker worker, byte partition, CancellationToken ct)
        {
            // Checked before each partition, so a command that starts during a round skips the rest of it.
            var canRead = CanRead(worker, out var reason);
            if (canRead || reason == ProgrammingModeReason)
                ReportProgrammingPause(worker, pausedNow: !canRead);
            if (!canRead)
            {
                if (reason != CommandWaitingReason)
                {
                    // Configuration and programming can last minutes: the next periodic round covers a re-read
                    // requested meanwhile. A command ends within its own timeout, so that re-read is kept and
                    // tried again shortly.
                    lock (worker.Gate)
                        worker.Pending.Remove(partition);
                }
                _logger.LogDebug("Trouble refresh of partition {Partition} skipped: {Reason}", partition, reason);
                return true;
            }

            lock (worker.Gate)
            {
                // This read also serves a re-read requested for the same partition. Reading is set only for a
                // read that is sent, so a re-read requested meanwhile is coalesced with a real read only.
                worker.Pending.Remove(partition);
                worker.Reading = partition;
            }

            try
            {
                var (status2, requestedAt, error, noAnswer, sessionClosed) = await ReadTroublesAsync(worker, partition, ct);
                if (status2 is not ModulePartitionStatus.PartitionStatus2 answer)
                {
                    if (sessionClosed || !IsSessionCurrent(worker))
                    {
                        // A disconnect can end the session (and fail this read) before the worker is stopped, and a
                        // newer connection taking the session over closes the old one under a read in flight;
                        // neither is a read failure worth a Warning.
                        _logger.LogDebug("Trouble status read of partition {Partition} ended by the disconnect: {Error}", partition, error);
                        return false;
                    }
                    ReportFailure(worker, partition, error!);
                    return !noAnswer;
                }

                ReportSuccess(worker, partition);
                ApplyTroubles(worker, partition, answer, requestedAt);
                return true;
            }
            finally
            {
                lock (worker.Gate)
                    worker.Reading = null;
            }
        }

        /// <summary>The worker's session is still connected and still has the state the worker was started for.</summary>
        private bool IsSessionCurrent(SessionWorker worker) =>
            !worker.Token.IsCancellationRequested
            && _sessionManager.GetActiveSessions().Contains(worker.SessionId)
            && ReferenceEquals(_panelState.GetSession(worker.SessionId), worker.State);

        private bool CanRead(SessionWorker worker, out string reason)
        {
            var session = _panelState.GetSession(worker.SessionId);
            if (!_sessionManager.GetActiveSessions().Contains(worker.SessionId) || session is null)
                reason = "session not connected";
            else if (!ReferenceEquals(session, worker.State) || !session.IsInitialized)
                reason = "connect-time status pull not finished";
            else if (session.ConfigLock.CurrentCount == 0)
                // Keep this check even though IsInitialized is checked above: the connect-time pull holds
                // ConfigLock, and its finally block sets IsInitialized by session id. After a disconnect during
                // the pull, or a fast reconnect while the old pull unwinds, a state can be marked initialised
                // while the new pull is still running; this check keeps the reads out of that pull.
                reason = "configuration operation in progress";
            else if (session.IsInProgrammingMode)
                reason = ProgrammingModeReason;
            else if (_commands.IsCommandInProgress(worker.SessionId))
                reason = CommandWaitingReason;
            else
            {
                reason = string.Empty;
                return true;
            }
            return false;
        }

        private const string ProgrammingModeReason = "panel in programming mode";
        private const string CommandWaitingReason = "command waiting for the panel";

        /// <summary>
        /// Logs at Information when reads start and stop being skipped because the panel reports programming mode
        /// (SessionState.IsInProgrammingMode, from the lead-in and lead-out notifications). The flag also covers
        /// installer writes from the web UI, which do not hold ConfigLock; logging the pause makes a flag that never
        /// clears (a missed lead-out) visible instead of silently stopping the refresh.
        /// </summary>
        private void ReportProgrammingPause(SessionWorker worker, bool pausedNow)
        {
            bool changed;
            lock (worker.Gate)
            {
                changed = worker.PausedForProgramming != pausedNow;
                worker.PausedForProgramming = pausedNow;
            }

            if (!changed)
                return;
            if (pausedNow)
                _logger.LogInformation("Trouble refresh paused while the panel reports programming mode");
            else
                _logger.LogInformation("Trouble refresh resumed after programming mode");
        }

        /// <summary>
        /// Reads PartitionStatus2 for one partition. Returns it with the request's place in the session's order of
        /// reads and trouble details (<see cref="PartitionConditionsService.BeginStatusRead"/>), or null and the
        /// reason when there is no usable answer; NoAnswer is true when the panel did not answer within
        /// <see cref="PanelCommandService.PanelAnswerTimeout"/>, SessionClosed when the session was closed while
        /// the read waited.
        /// </summary>
        private async Task<(ModulePartitionStatus.PartitionStatus2? Status2, long RequestedAt, string? Error, bool NoAnswer, bool SessionClosed)> ReadTroublesAsync(
            SessionWorker worker, byte partition, CancellationToken ct)
        {
            var sessionId = worker.SessionId;
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(PanelCommandService.PanelAnswerTimeout);
            long requestedAt = 0;
            try
            {
                requestedAt = _conditions.BeginStatusRead(worker.State);
                // WaitAsync keeps the bound even if a lower layer does not observe the token.
                var response = await _mediator.Send(new SessionCommand
                {
                    SessionID = sessionId,
                    MessageData = new CommandRequestMessage { Request = new ModulePartitionStatus { Partition = partition } },
                    LogFailuresAtDebug = true
                }, timeout.Token).WaitAsync(timeout.Token);

                // SessionMediator turns a cancellation into a failed response, so check the tokens.
                ct.ThrowIfCancellationRequested();
                if (!response.Success)
                    return timeout.IsCancellationRequested
                        ? (null, requestedAt, NoAnswerText, true, false)
                        : (null, requestedAt, response.ErrorMessage ?? "request failed", false, response.ErrorCode == DSC.TLink.TLinkErrorCode.Cancelled);
                if (response.PanelNack is not null)
                    return (null, requestedAt, $"refused by the panel interface (NACK: {response.PanelNack})", false, false);
                if (response.MessageData is not ModulePartitionStatus status)
                    return (null, requestedAt, $"unexpected answer {response.MessageData?.GetType().Name ?? "(none)"}", false, false);
                if (status.Partition != partition)
                    return (null, requestedAt, $"answer for partition {status.Partition}", false, false);
                if (status.PartitionStatus.Length < 2)
                    return (null, requestedAt, "answer without the second status byte", false, false);

                return (status.Status2, requestedAt, null, false, false);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                return (null, requestedAt, NoAnswerText, true, false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return (null, requestedAt, ex.Message, false, false);
            }
        }

        private static readonly string NoAnswerText =
            $"no answer within {PanelCommandService.PanelAnswerTimeout.TotalSeconds:0} s";

        /// <summary>
        /// Applies the read through <see cref="PartitionConditionsService"/>: only the trouble flag (and what derives from
        /// it), the siren and the alarm memory, announced (through TryUpdatePartition, which never recreates a removed
        /// session) only when they changed. A siren that the read turns on or off also changes the status of a partition
        /// that is armed or in alarm (<see cref="PartitionArmingService.ApplySiren"/>); nothing else of the status is read.
        /// </summary>
        private void ApplyTroubles(SessionWorker worker, byte partition, ModulePartitionStatus.PartitionStatus2 status2, long requestedAt)
        {
            // Re-check after the await: never create a session or partition from here.
            if (!ReferenceEquals(_panelState.GetSession(worker.SessionId), worker.State))
                return;

            var state = _panelState.GetPartition(worker.SessionId, partition);
            if (state is null)
                return;

            _conditions.ApplyStatusRead(worker.SessionId, worker.State, state, status2, requestedAt, StatusReadKind.Refresh, _logger);
        }

        /// <summary>
        /// One Warning per session while reads keep failing: logged when the first partition starts failing, then
        /// Debug until every failing partition has been read successfully again.
        /// </summary>
        private void ReportFailure(SessionWorker worker, byte partition, string error)
        {
            bool warn;
            lock (worker.Gate)
            {
                warn = worker.FailingPartitions.Count == 0;
                worker.FailingPartitions.Add(partition);
            }

            if (warn)
                _logger.LogWarning(
                    "Could not read the trouble status of partition {Partition}: {Error}. Keeping the last value; further failures are logged at Debug until the reads work again",
                    partition, error);
            else
                _logger.LogDebug("Could not read the trouble status of partition {Partition}: {Error}", partition, error);
        }

        private void ReportSuccess(SessionWorker worker, byte partition)
        {
            bool recovered;
            lock (worker.Gate)
                recovered = worker.FailingPartitions.Remove(partition) && worker.FailingPartitions.Count == 0;

            if (recovered)
                _logger.LogInformation("Trouble status reads work again");
        }

        /// <summary>The interval in seconds: 0 when off, otherwise at least <see cref="MinimumIntervalSeconds"/>.</summary>
        private int GetIntervalSeconds(string sessionId)
        {
            var seconds = _settings.CurrentValue.FindBySessionId(sessionId)?.TroubleRefreshIntervalSeconds
                ?? ConnectionSettings.DefaultTroubleRefreshIntervalSeconds;
            return seconds <= 0 ? 0 : Math.Max(seconds, MinimumIntervalSeconds);
        }

        #endregion

        private sealed class SessionWorker
        {
            private readonly CancellationTokenSource _cts = new();

            public SessionWorker(string sessionId, SessionState state)
            {
                SessionId = sessionId;
                State = state;
                Token = _cts.Token;
            }

            public string SessionId { get; }

            /// <summary>The session state this worker was started for; a reconnect creates a new one.</summary>
            public SessionState State { get; }

            public CancellationToken Token { get; }
            public Task Completion { get; set; } = Task.CompletedTask;
            public object Gate { get; } = new();

            /// <summary>
            /// Partitions whose last read failed (guarded by <see cref="Gate"/>). A Warning is logged when this set
            /// stops being empty, so a partition that keeps failing does not warn again each time another one succeeds.
            /// </summary>
            public HashSet<byte> FailingPartitions { get; } = new();

            /// <summary>An unexpected loop error was logged at Warning since the last completed round (loop only).</summary>
            public bool LoopErrorReported { get; set; }

            /// <summary>Reads are being skipped because of programming mode (guarded by <see cref="Gate"/>).</summary>
            public bool PausedForProgramming { get; set; }

            /// <summary>Partition being read right now, if any (guarded by <see cref="Gate"/>).</summary>
            public byte? Reading { get; set; }

            /// <summary>Partitions to re-read after an arm rejection (guarded by <see cref="Gate"/>).</summary>
            public HashSet<byte> Pending { get; } = new();

            /// <summary>Released to wake the worker for a pending re-read; holds at most one wake-up.</summary>
            public SemaphoreSlim Signal { get; } = new(0, 1);

            public void Wake()
            {
                try { Signal.Release(); }
                catch (SemaphoreFullException) { }   // a wake-up is already pending
                catch (ObjectDisposedException) { }
            }

            public bool HasPending()
            {
                lock (Gate)
                    return Pending.Count > 0;
            }

            public byte[] TakePending()
            {
                lock (Gate)
                    return Pending.OrderBy(p => p).ToArray();
            }

            public void ClearPending()
            {
                lock (Gate)
                    Pending.Clear();
            }

            /// <summary>When the extra read after a restored trouble detail is due (Environment.TickCount64), if any.</summary>
            public long? ExtraReadDueAt
            {
                get { lock (Gate) return _extraReadDueAt; }
            }

            private long? _extraReadDueAt;

            /// <summary>Schedules the extra read, replacing one already scheduled; null cancels it.</summary>
            public void ScheduleExtraRead(long? dueAt)
            {
                lock (Gate)
                    _extraReadDueAt = dueAt;
            }

            /// <summary>True, once, when the extra read is due.</summary>
            public bool TakeExtraReadIfDue(long now)
            {
                lock (Gate)
                {
                    if (_extraReadDueAt is not long due || now < due)
                        return false;
                    _extraReadDueAt = null;
                    return true;
                }
            }

            public void Cancel()
            {
                try { _cts.Cancel(); }
                catch (ObjectDisposedException) { }
            }
        }
    }
}
