namespace NeoHub.Services.Models
{
    /// <summary>
    /// The trouble flag, trouble types, siren and alarm memory of a partition at one moment
    /// (<see cref="PartitionState.ConditionValues"/>).
    /// </summary>
    public sealed record PartitionConditionValues(
        bool TroublesPresent,
        IReadOnlyList<string> TroubleTypes,
        bool SirenActive,
        bool AlarmsInMemory)
    {
        public static readonly PartitionConditionValues None = new(false, Array.Empty<string>(), false, false);
    }

    /// <summary>
    /// The exit or entry delay of a partition at one moment, as clients see it (<see cref="PartitionState.Delay"/>).
    /// <see cref="Type"/> is "exit", "entry" or null (no delay runs); <see cref="Seconds"/> is the duration the panel
    /// last reported (null without a delay, or when only a status read told of the delay); <see cref="Audible"/> is
    /// null for the entry delay, whose notification does not tell it, and without a delay.
    /// </summary>
    public sealed record PartitionDelayValues(string? Type, int? Seconds, bool Urgent, bool? Audible)
    {
        public const string Exit = "exit";
        public const string Entry = "entry";

        public static readonly PartitionDelayValues None = new(null, null, false, null);
    }

    /// <summary>The status and the delay of a partition at one moment (<see cref="PartitionState.StatusValues"/>).</summary>
    public sealed record PartitionStatusValues(PartitionStatus Status, PartitionDelayValues Delay)
    {
        public static readonly PartitionStatusValues Unknown = new(PartitionStatus.Unknown, PartitionDelayValues.None);
    }

    /// <summary>The steps of an arming sequence that <see cref="NeoHub.Services.PartitionArmingService"/> follows.</summary>
    internal enum PartitionArmingPhase
    {
        /// <summary>Nothing is awaited.</summary>
        None,
        /// <summary>An arm notification with a mode arrived while not armed; its status waits a moment for an exit delay.</summary>
        Held,
        /// <summary>An arm notification without a mode arrived while not armed; an exit delay or a mode is awaited.</summary>
        Announced,
        /// <summary>The panel's exit delay runs.</summary>
        ExitDelay,
        /// <summary>The exit delay ended; the notification with the arm mode is awaited.</summary>
        AwaitingMode,
    }

    /// <summary>
    /// State of a single partition (no longer contains zones).
    /// </summary>
    public class PartitionState
    {
        private PartitionConditionValues _conditionValues = PartitionConditionValues.None;
        private PartitionStatusValues _statusValues = PartitionStatusValues.Unknown;

        public byte PartitionNumber { get; set; }
        public string? Name { get; set; }
        public string DisplayName => Name ?? $"Partition {PartitionNumber}";
        public bool IsReady { get; set; }

        /// <summary>
        /// The panel reports one or more troubles for this partition (ModulePartitionStatus,
        /// PartitionStatus2.TroublesPresent). Set by the status pull when the session connects and
        /// refreshed by <see cref="NeoHub.Services.PartitionTroubleRefreshService"/>, through
        /// <see cref="NeoHub.Services.PartitionConditionsService"/>, which also turns it on for every partition when
        /// the panel reports a trouble detail.
        /// </summary>
        public bool TroublesPresent
        {
            get => ConditionValues.TroublesPresent;
            set => ConditionValues = ConditionValues with { TroublesPresent = value };
        }

        /// <summary>
        /// The active trouble types while <see cref="TroublesPresent"/> is set, empty otherwise: the labels of the
        /// panel-wide set of active troubles (ModuleStatus_Trouble_Detail_Notification) in ordinal order, then
        /// "unknown" when a status read reported troubles the set does not explain; the same list for every partition.
        /// Set by <see cref="NeoHub.Services.PartitionConditionsService"/>; replaced, never changed in place.
        /// </summary>
        public IReadOnlyList<string> TroubleTypes
        {
            get => ConditionValues.TroubleTypes;
            set => ConditionValues = ConditionValues with { TroubleTypes = value };
        }

        /// <summary>
        /// The partition's siren (bell) is sounding: the panel reported it on (Notification_Partition_Audible_Bell),
        /// or a status read showed PartitionStatus2.AudibleBellSiren. Set by
        /// <see cref="NeoHub.Services.PartitionConditionsService"/>.
        /// </summary>
        public bool SirenActive
        {
            get => ConditionValues.SirenActive;
            set => ConditionValues = ConditionValues with { SirenActive = value };
        }

        /// <summary>
        /// An alarm is in the partition's memory (PartitionStatus2.AlarmsInMemory, or Notification_Partition_Alarm_Memory).
        /// Set by <see cref="NeoHub.Services.PartitionConditionsService"/>.
        /// </summary>
        public bool AlarmsInMemory
        {
            get => ConditionValues.AlarmsInMemory;
            set => ConditionValues = ConditionValues with { AlarmsInMemory = value };
        }

        /// <summary>
        /// <see cref="TroublesPresent"/>, <see cref="TroubleTypes"/>, <see cref="SirenActive"/> and
        /// <see cref="AlarmsInMemory"/> as one value, replaced in one assignment
        /// (<see cref="NeoHub.Services.PartitionConditionsService"/> sets all four at once). Code that reports more
        /// than one of them, on another thread than the one that changes them, reads this once, so it never mixes
        /// two moments (for example troubles off with the trouble types of before).
        /// </summary>
        public PartitionConditionValues ConditionValues
        {
            get => Volatile.Read(ref _conditionValues);
            set => Volatile.Write(ref _conditionValues, value ?? throw new ArgumentNullException(nameof(value)));
        }

        /// <summary>
        /// The partition's status as clients see it. While the panel's exit delay runs, and until the panel has
        /// told the arm mode after it, this is <see cref="PartitionStatus.Arming"/>; during the entry delay it is
        /// <see cref="PartitionStatus.Pending"/>. Set by <see cref="NeoHub.Services.PartitionArmingService"/>.
        /// </summary>
        public PartitionStatus Status
        {
            get => StatusValues.Status;
            set => StatusValues = StatusValues with { Status = value };
        }

        /// <summary>The exit or entry delay that is running, as clients see it (<see cref="PartitionDelayValues.None"/> otherwise).</summary>
        public PartitionDelayValues Delay => StatusValues.Delay;

        /// <summary>
        /// <see cref="Status"/> and <see cref="Delay"/> as one value, replaced in one assignment, so code that reports
        /// both on another thread than the one that changes them reads this once and never mixes two moments.
        /// </summary>
        public PartitionStatusValues StatusValues
        {
            get => Volatile.Read(ref _statusValues);
            set => Volatile.Write(ref _statusValues, value ?? throw new ArgumentNullException(nameof(value)));
        }

        public DateTime LastUpdated { get; set; } = DateTime.UtcNow;

        // Exit delay tracking
        public bool ExitDelayActive { get; set; }
        public DateTime? ExitDelayStartedAt { get; set; }
        public int ExitDelayDurationSeconds { get; set; }
        public bool ExitDelayAudible { get; set; }
        public bool ExitDelayUrgent { get; set; }

        // Entry delay tracking (Notification_Entry_Delay, or the entry delay bit of a status read)
        public bool EntryDelayActive { get; set; }
        public DateTime? EntryDelayStartedAt { get; set; }
        /// <summary>The seconds the panel last reported for the entry delay; null when only a status read told of it.</summary>
        public int? EntryDelaySeconds { get; set; }
        public bool EntryDelayUrgent { get; set; }

        /// <summary>
        /// The armed status of the last arm notification that names a mode (Away, Stay, Night, ...) since the partition
        /// was last disarmed, or of the last status read; null when not known. While <see cref="Status"/> is
        /// <see cref="PartitionStatus.Arming"/> this is the mode being armed, when the panel has told it already.
        /// </summary>
        public PartitionStatus? ArmedMode { get; set; }

        /// <summary>Where the partition is in an arming sequence (<see cref="NeoHub.Services.PartitionArmingService"/>).</summary>
        internal PartitionArmingPhase ArmingPhase { get; set; }

        /// <summary>The armed status the partition returns to when the entry delay ends without a disarm.</summary>
        internal PartitionStatus? StatusBeforePending { get; set; }

        /// <summary>
        /// The status the partition returns to when its siren stops without a disarm; set while <see cref="Status"/>
        /// is <see cref="PartitionStatus.Triggered"/>.
        /// </summary>
        internal PartitionStatus? StatusBeforeAlarm { get; set; }

        /// <summary>
        /// Whether the partition is armed in any way: armed, arming (exit delay), in its entry delay or in alarm.
        /// </summary>
        public bool IsArmed => Status is PartitionStatus.ArmedAway
                                      or PartitionStatus.ArmedHome
                                      or PartitionStatus.ArmedNight
                                      or PartitionStatus.Arming
                                      or PartitionStatus.Pending
                                      or PartitionStatus.Triggered;

        /// <summary>
        /// The same as <see cref="Status"/>. It used to turn the stored status into Arming while the exit delay ran
        /// on NeoHub's own clock; the status itself now says so, from the panel's notifications.
        /// </summary>
        public PartitionStatus EffectiveStatus => Status;

        /// <summary>
        /// Returns the remaining exit delay time, or null if no delay is active.
        /// </summary>
        public TimeSpan? ExitDelayRemaining
        {
            get
            {
                if (!ExitDelayActive || !ExitDelayStartedAt.HasValue)
                    return null;

                var elapsed = DateTime.UtcNow - ExitDelayStartedAt.Value;
                var remaining = TimeSpan.FromSeconds(ExitDelayDurationSeconds) - elapsed;
                return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
            }
        }
    }
}