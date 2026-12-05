using DSC.TLink.ITv2.Enumerations;
using DSC.TLink.ITv2.Messages;
using NeoHub.Services.Models;

namespace NeoHub.Services
{
    /// <summary>
    /// Derives the partitions' status (<see cref="PartitionState.Status"/>) and their exit or entry delay
    /// (<see cref="PartitionState.Delay"/>) from the panel's arm/disarm, exit delay, entry delay and ready-status
    /// notifications and from the status read of the connect pull.
    ///
    /// Rules:
    /// <list type="bullet">
    /// <item>While the panel's exit delay runs the status is Arming. Neither an arm notification without a mode
    /// (UserArm) nor the end of the exit delay sets an armed status: that comes from the arm notification that names
    /// the mode (Away, Stay, Night, ...), which the panel sends at the end of the exit delay. Should none arrive
    /// within <see cref="ArmModeTimeout"/>, the status becomes the last mode named since the partition was disarmed,
    /// else ArmedAway, with a Warning.</item>
    /// <item>The panel sends the first arm notification just before the first exit delay notification. So an arm
    /// notification with a mode that arrives while the partition is not armed is held for
    /// <see cref="ArmSettleTime"/>: an exit delay that starts meanwhile gives Arming at once, otherwise the armed
    /// status is reported when the time is over (an arm with no exit delay, such as Stay with no entry delay).
    /// One without a mode waits up to <see cref="ArmModeTimeout"/> for an exit delay or a mode, then gives
    /// ArmedAway with a Warning.</item>
    /// <item>An entry delay notification of a running delay gives Pending; the armed status of before is kept.
    /// Pending ends with a disarm, with the notification that the delay ended (back to the armed status; the siren
    /// and the alarm memory are reported apart), or with any other status the panel reports.</item>
    /// <item>A delay whose end the panel does not report is ended here <see cref="DelayTimeoutMargin"/> after the
    /// seconds it last reported, with a Warning: the entry delay back to the armed status, the exit delay to the
    /// last mode named, else ArmedAway. An entry delay known only from a status read is given
    /// <see cref="LongestDelaySeconds"/>.</item>
    /// </list>
    /// The callers store and announce the partition they pass in; changes made when a time is over are announced
    /// here, never for a partition or session that was removed meanwhile.
    /// </summary>
    public sealed class PartitionArmingService : IDisposable
    {
        /// <summary>How long an arm notification with a mode waits for an exit delay before its status is reported.</summary>
        public static readonly TimeSpan ArmSettleTime = TimeSpan.FromMilliseconds(250);

        /// <summary>How long the arm notification that names the mode is awaited.</summary>
        public static readonly TimeSpan ArmModeTimeout = TimeSpan.FromSeconds(2);

        /// <summary>How long after its last reported seconds a delay is taken as ended.</summary>
        public static readonly TimeSpan DelayTimeoutMargin = TimeSpan.FromSeconds(10);

        /// <summary>The longest delay a panel can be programmed with, used when the seconds are not known.</summary>
        public const int LongestDelaySeconds = 255;

        private enum Slot
        {
            Arming,
            EntryDelay,
        }

        private sealed record TimerState(string SessionId, PartitionState Partition, Slot Slot, long Generation);

        private sealed record TimerEntry(ITimer Timer, long Generation);

        private readonly IPanelStateService _panelState;
        private readonly TimeProvider _time;
        private readonly ILogger<PartitionArmingService> _logger;
        private readonly object _gate = new();
        private readonly Dictionary<(string SessionId, byte Partition, Slot Slot), TimerEntry> _timers = new();
        private long _generation;

        public PartitionArmingService(IPanelStateService panelState, TimeProvider time, ILogger<PartitionArmingService> logger)
        {
            _panelState = panelState;
            _time = time;
            _logger = logger;
        }

        /// <summary>The armed status of an arm mode: Away for every mode that is neither Stay nor Night.</summary>
        public static PartitionStatus ArmedStatusOf(ArmingMode mode) => mode switch
        {
            ArmingMode.StayArm or ArmingMode.StayArmWithNoEntryDelay => PartitionStatus.ArmedHome,
            ArmingMode.NightArm or ArmingMode.NightArmWithNoEntryDelay => PartitionStatus.ArmedNight,
            _ => PartitionStatus.ArmedAway,
        };

        private static bool IsArmedStatus(PartitionStatus status) =>
            status is PartitionStatus.ArmedAway or PartitionStatus.ArmedHome or PartitionStatus.ArmedNight;

        #region Notifications

        /// <summary>An arm or disarm notification of <paramref name="partition"/>.</summary>
        public void ApplyArmDisarm(string sessionId, PartitionState partition, ArmingMode mode)
        {
            lock (_gate)
            {
                if (mode == ArmingMode.Disarm)
                {
                    Reset(sessionId, partition, PartitionStatus.Disarmed);
                    return;
                }

                var status = partition.Status;
                var notArmed = status is PartitionStatus.Disarmed or PartitionStatus.Unknown;

                if (mode == ArmingMode.UserArm)
                {
                    // No mode: an exit delay or the notification with the mode follows.
                    if (notArmed && partition.ArmingPhase == PartitionArmingPhase.None)
                    {
                        partition.ArmingPhase = PartitionArmingPhase.Announced;
                        Start(sessionId, partition, Slot.Arming, ArmModeTimeout);
                    }
                    return;
                }

                var armed = ArmedStatusOf(mode);
                partition.ArmedMode = armed;
                switch (partition.ArmingPhase)
                {
                    case PartitionArmingPhase.ExitDelay:
                    case PartitionArmingPhase.Held:
                        // Arming until the exit delay ends; a held status follows the newest mode.
                        break;

                    case PartitionArmingPhase.AwaitingMode:
                        Cancel(sessionId, partition, Slot.Arming);
                        partition.ArmingPhase = PartitionArmingPhase.None;
                        status = armed;
                        break;

                    default:
                        if (notArmed)
                        {
                            partition.ArmingPhase = PartitionArmingPhase.Held;
                            Start(sessionId, partition, Slot.Arming, ArmSettleTime);
                        }
                        else
                        {
                            // Armed already, in its entry delay or in alarm: the panel reports another status.
                            Cancel(sessionId, partition, Slot.Arming);
                            partition.ArmingPhase = PartitionArmingPhase.None;
                            EndEntryDelay(sessionId, partition);
                            status = armed;
                        }
                        break;
                }

                Commit(partition, status);
            }
        }

        /// <summary>An exit delay notification of <paramref name="partition"/>.</summary>
        public void ApplyExitDelay(string sessionId, PartitionState partition, NotificationExitDelay delay)
        {
            lock (_gate)
            {
                var status = partition.Status;
                if (delay.IsActive && delay.DurationInSeconds > 0)
                {
                    // Only reset the start time for a new delay or a changed duration
                    if (!partition.ExitDelayActive || partition.ExitDelayDurationSeconds != delay.DurationInSeconds)
                    {
                        partition.ExitDelayStartedAt = UtcNow;
                        partition.ExitDelayDurationSeconds = delay.DurationInSeconds;
                    }
                    partition.ExitDelayActive = true;
                    partition.ExitDelayAudible = delay.AudibleDelay;
                    partition.ExitDelayUrgent = delay.IsUrgent;

                    EndEntryDelay(sessionId, partition);
                    partition.ArmingPhase = PartitionArmingPhase.ExitDelay;
                    status = PartitionStatus.Arming;
                    Start(sessionId, partition, Slot.Arming, TimeSpan.FromSeconds(delay.DurationInSeconds) + DelayTimeoutMargin);
                }
                else
                {
                    // The delay expired or was cancelled. The mode follows in an arm notification (or a disarm does).
                    var wasRunning = partition.ArmingPhase == PartitionArmingPhase.ExitDelay;
                    ClearExitDelay(partition);
                    if (wasRunning)
                    {
                        partition.ArmingPhase = PartitionArmingPhase.AwaitingMode;
                        Start(sessionId, partition, Slot.Arming, ArmModeTimeout);
                    }
                }

                Commit(partition, status);
            }
        }

        /// <summary>
        /// A parsed entry delay notification. Returns the partition it changed, for the caller to announce, or null
        /// when the session does not know the partition (it is not created).
        /// </summary>
        public PartitionState? ApplyEntryDelay(string sessionId, EntryDelay delay, ILogger log)
        {
            var partition = delay.Partition is >= 1 and <= byte.MaxValue
                ? _panelState.GetPartition(sessionId, (byte)delay.Partition)
                : null;
            if (partition is null)
            {
                log.LogInformation(
                    "Ignoring the entry delay notification of partition {Partition}: not a known partition of the session",
                    delay.Partition);
                return null;
            }

            lock (_gate)
            {
                var status = partition.Status;
                if (delay.Ended)
                {
                    status = EndPending(sessionId, partition, status);
                }
                else
                {
                    if (status != PartitionStatus.Pending)
                    {
                        if (!IsArmedStatus(status))
                            log.LogInformation(
                                "Entry delay reported for partition {Partition} while its status was {Status}",
                                partition.PartitionNumber, status);
                        partition.StatusBeforePending = IsArmedStatus(status)
                            ? status
                            : partition.ArmedMode ?? PartitionStatus.ArmedAway;
                        Cancel(sessionId, partition, Slot.Arming);
                        partition.ArmingPhase = PartitionArmingPhase.None;
                        ClearExitDelay(partition);
                    }

                    var seconds = Math.Max(0, delay.Seconds);
                    if (!partition.EntryDelayActive || partition.EntryDelaySeconds != seconds)
                        partition.EntryDelayStartedAt = UtcNow;
                    partition.EntryDelayActive = true;
                    partition.EntryDelaySeconds = seconds;
                    partition.EntryDelayUrgent = delay.Urgent;
                    status = PartitionStatus.Pending;
                    Start(sessionId, partition, Slot.EntryDelay, TimeSpan.FromSeconds(seconds) + DelayTimeoutMargin);
                }

                Commit(partition, status);
            }
            return partition;
        }

        /// <summary>A ready-status notification of <paramref name="partition"/>: the panel sends these while disarmed.</summary>
        public void ApplyReadyStatus(string sessionId, PartitionState partition)
        {
            lock (_gate)
                Reset(sessionId, partition, PartitionStatus.Disarmed);
        }

        #endregion

        #region Status read (connect pull)

        /// <summary>
        /// The status read of the connect pull of <paramref name="partition"/>: alarm, entry delay, then the armed
        /// bits, as before. With the entry delay bit the status is Pending, and the armed bits are kept as the status
        /// to return to. The exit delay bit alone does not give Arming (the read tells no duration); an exit delay
        /// that notifications already told of stays as it is while the bit is set.
        /// </summary>
        public void ApplyStatusRead(
            string sessionId,
            PartitionState partition,
            ModulePartitionStatus.PartitionStatus1 status1,
            ModulePartitionStatus.PartitionStatus2 status2)
        {
            lock (_gate)
            {
                PartitionStatus? armed =
                    status1.HasFlag(ModulePartitionStatus.PartitionStatus1.StayArmed) ? PartitionStatus.ArmedHome
                    : status1.HasFlag(ModulePartitionStatus.PartitionStatus1.NightArmed) ? PartitionStatus.ArmedNight
                    : status1.HasFlag(ModulePartitionStatus.PartitionStatus1.Armed) ? PartitionStatus.ArmedAway
                    : null;
                var inAlarm = status2.HasFlag(ModulePartitionStatus.PartitionStatus2.PartitionInAlarm);
                var entryDelay = !inAlarm && status1.HasFlag(ModulePartitionStatus.PartitionStatus1.EntryDelayInProgress);
                var exitDelay = status1.HasFlag(ModulePartitionStatus.PartitionStatus1.ExitDelayInProgress);

                PartitionStatus status;
                if (exitDelay && !inAlarm && !entryDelay && partition.ArmingPhase == PartitionArmingPhase.ExitDelay)
                {
                    status = PartitionStatus.Arming;
                    partition.ArmedMode ??= armed;
                }
                else
                {
                    Cancel(sessionId, partition, Slot.Arming);
                    partition.ArmingPhase = PartitionArmingPhase.None;
                    if (exitDelay)
                    {
                        if (!partition.ExitDelayActive)
                        {
                            partition.ExitDelayActive = true;
                            partition.ExitDelayStartedAt = UtcNow;
                        }
                    }
                    else
                    {
                        ClearExitDelay(partition);
                    }
                    partition.ArmedMode = armed;
                    status = inAlarm ? PartitionStatus.Triggered
                        : entryDelay ? PartitionStatus.Pending
                        : armed ?? PartitionStatus.Disarmed;
                }

                if (status == PartitionStatus.Pending)
                {
                    partition.StatusBeforePending = armed ?? partition.StatusBeforePending ?? PartitionStatus.ArmedAway;
                    if (!partition.EntryDelayActive)
                    {
                        // The read tells no seconds: the panel's own notifications end it, or the longest delay does.
                        partition.EntryDelayActive = true;
                        partition.EntryDelayStartedAt = UtcNow;
                        partition.EntryDelaySeconds = null;
                        partition.EntryDelayUrgent = false;
                        Start(sessionId, partition, Slot.EntryDelay,
                            TimeSpan.FromSeconds(LongestDelaySeconds) + DelayTimeoutMargin);
                    }
                }
                else
                {
                    EndEntryDelay(sessionId, partition);
                }

                Commit(partition, status);
            }
        }

        #endregion

        /// <summary>The session's state was removed: nothing is awaited for it any more.</summary>
        public void SessionRemoved(string sessionId)
        {
            lock (_gate)
            {
                foreach (var key in _timers.Keys.Where(k => k.SessionId == sessionId).ToList())
                {
                    if (_timers.Remove(key, out var entry))
                        entry.Timer.Dispose();
                }
            }
        }

        public void Dispose()
        {
            lock (_gate)
            {
                foreach (var entry in _timers.Values)
                    entry.Timer.Dispose();
                _timers.Clear();
            }
        }

        #region Timers

        private DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

        /// <summary>Starts (or restarts) what the partition waits for in <paramref name="slot"/>. Called under the gate.</summary>
        private void Start(string sessionId, PartitionState partition, Slot slot, TimeSpan due)
        {
            Cancel(sessionId, partition, slot);
            var state = new TimerState(sessionId, partition, slot, ++_generation);
            var timer = _time.CreateTimer(OnTimer, state, due, Timeout.InfiniteTimeSpan);
            _timers[(sessionId, partition.PartitionNumber, slot)] = new TimerEntry(timer, state.Generation);
        }

        private void Cancel(string sessionId, PartitionState partition, Slot slot)
        {
            if (_timers.Remove((sessionId, partition.PartitionNumber, slot), out var entry))
                entry.Timer.Dispose();
        }

        private void OnTimer(object? state)
        {
            var timer = (TimerState)state!;
            var partition = timer.Partition;
            try
            {
                lock (_gate)
                {
                    // Cancelled or restarted while this call waited for the gate: nothing to do.
                    var key = (timer.SessionId, partition.PartitionNumber, timer.Slot);
                    if (!_timers.TryGetValue(key, out var entry) || entry.Generation != timer.Generation)
                        return;
                    _timers.Remove(key);
                    entry.Timer.Dispose();

                    // Never writes to a partition that was removed or replaced meanwhile.
                    if (!ReferenceEquals(_panelState.GetPartition(timer.SessionId, partition.PartitionNumber), partition))
                        return;

                    var status = partition.Status;
                    if (timer.Slot == Slot.EntryDelay)
                    {
                        if (!partition.EntryDelayActive)
                            return;
                        var seconds = partition.EntryDelaySeconds;
                        status = EndPending(timer.SessionId, partition, status);
                        _logger.LogWarning(
                            "Partition {Partition}: no end of the entry delay and no disarm within {Margin} s after its {Seconds} s; reporting {Status} again (Session: {SessionId})",
                            partition.PartitionNumber, (int)DelayTimeoutMargin.TotalSeconds,
                            seconds ?? LongestDelaySeconds, status, timer.SessionId);
                    }
                    else
                    {
                        var phase = partition.ArmingPhase;
                        if (phase == PartitionArmingPhase.None)
                            return;
                        partition.ArmingPhase = PartitionArmingPhase.None;
                        status = partition.ArmedMode ?? PartitionStatus.ArmedAway;
                        switch (phase)
                        {
                            case PartitionArmingPhase.Held:
                                _logger.LogDebug("Partition {Partition}: no exit delay followed the arm notification; reporting {Status}",
                                    partition.PartitionNumber, status);
                                break;
                            case PartitionArmingPhase.Announced:
                                _logger.LogWarning(
                                    "Partition {Partition}: neither an exit delay nor an arm mode within {Timeout} s of the arm notification; reporting {Status} (Session: {SessionId})",
                                    partition.PartitionNumber, (int)ArmModeTimeout.TotalSeconds, status, timer.SessionId);
                                break;
                            case PartitionArmingPhase.ExitDelay:
                                var seconds = partition.ExitDelayDurationSeconds;
                                ClearExitDelay(partition);
                                _logger.LogWarning(
                                    "Partition {Partition}: no end of the exit delay within {Margin} s after its {Seconds} s; reporting {Status} (Session: {SessionId})",
                                    partition.PartitionNumber, (int)DelayTimeoutMargin.TotalSeconds, seconds, status, timer.SessionId);
                                break;
                            default:
                                _logger.LogWarning(
                                    "Partition {Partition}: no arm mode within {Timeout} s of the end of the exit delay; reporting {Status} (Session: {SessionId})",
                                    partition.PartitionNumber, (int)ArmModeTimeout.TotalSeconds, status, timer.SessionId);
                                break;
                        }
                    }

                    Commit(partition, status);
                    partition.LastUpdated = UtcNow;
                    _panelState.TryUpdatePartition(timer.SessionId, partition);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error ending a wait of partition {Partition}", partition.PartitionNumber);
            }
        }

        #endregion

        #region Helpers (called under the gate)

        /// <summary>Disarmed (or whatever <paramref name="status"/> is) with nothing awaited and no delay.</summary>
        private void Reset(string sessionId, PartitionState partition, PartitionStatus status)
        {
            Cancel(sessionId, partition, Slot.Arming);
            partition.ArmingPhase = PartitionArmingPhase.None;
            partition.ArmedMode = null;
            ClearExitDelay(partition);
            EndEntryDelay(sessionId, partition);
            Commit(partition, status);
        }

        /// <summary>Ends the entry delay; a Pending status goes back to the armed status of before.</summary>
        private PartitionStatus EndPending(string sessionId, PartitionState partition, PartitionStatus status)
        {
            if (status == PartitionStatus.Pending)
                status = partition.StatusBeforePending ?? partition.ArmedMode ?? PartitionStatus.ArmedAway;
            EndEntryDelay(sessionId, partition);
            return status;
        }

        private void EndEntryDelay(string sessionId, PartitionState partition)
        {
            Cancel(sessionId, partition, Slot.EntryDelay);
            partition.EntryDelayActive = false;
            partition.EntryDelayStartedAt = null;
            partition.EntryDelaySeconds = null;
            partition.EntryDelayUrgent = false;
            partition.StatusBeforePending = null;
        }

        private static void ClearExitDelay(PartitionState partition)
        {
            partition.ExitDelayActive = false;
            partition.ExitDelayStartedAt = null;
            partition.ExitDelayDurationSeconds = 0;
            partition.ExitDelayAudible = false;
            partition.ExitDelayUrgent = false;
        }

        /// <summary>The status and the delay clients see, in one assignment.</summary>
        private static void Commit(PartitionState partition, PartitionStatus status)
        {
            var delay = status == PartitionStatus.Pending && partition.EntryDelayActive
                ? new PartitionDelayValues(PartitionDelayValues.Entry, partition.EntryDelaySeconds, partition.EntryDelayUrgent, null)
                : partition.ArmingPhase == PartitionArmingPhase.ExitDelay
                    ? new PartitionDelayValues(PartitionDelayValues.Exit, partition.ExitDelayDurationSeconds,
                        partition.ExitDelayUrgent, partition.ExitDelayAudible)
                    : PartitionDelayValues.None;

            var current = partition.StatusValues;
            if (current.Status != status || current.Delay != delay)
                partition.StatusValues = new PartitionStatusValues(status, delay);
        }

        #endregion
    }
}
