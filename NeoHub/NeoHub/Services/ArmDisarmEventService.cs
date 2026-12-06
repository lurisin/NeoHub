using DSC.TLink.ITv2.Enumerations;
using DSC.TLink.ITv2.Messages;

namespace NeoHub.Services
{
    /// <summary>
    /// One arm or disarm the panel reported, as WebSocket clients get it (<c>arm_disarm</c>).
    /// </summary>
    /// <param name="Action">One of the <see cref="ArmDisarmEventService"/> action names.</param>
    /// <param name="Mode">The panel's arm mode, by name (a number when the mode has no name).</param>
    /// <param name="Method">"access_code", "function_key", or null when the panel named no known method.</param>
    /// <param name="User">The user number the panel reported, or null when it reported none (0).</param>
    /// <param name="UserLabel">The name of that user, or null when there is no user or no name is known.</param>
    /// <param name="Time">When NeoHub received the notification (UTC).</param>
    public sealed record ArmDisarmEvent(
        string SessionId,
        int Partition,
        string Action,
        string Mode,
        string? Method,
        int? User,
        string? UserLabel,
        DateTime Time);

    public sealed class ArmDisarmEventArgs : EventArgs
    {
        public required ArmDisarmEvent Event { get; init; }
    }

    /// <summary>
    /// Turns the panel's arm and disarm notifications (Notification_Arming_Disarming) into events that say what was
    /// done, how and by which user. It reports and changes nothing: the partition status is the business of
    /// <see cref="PartitionArmingService"/>.
    ///
    /// Only notifications the panel sends once the session is ready get here. What it sends in its initial burst is
    /// discarded by the session, and the status read of the connect pull is not a notification, so a reconnect is
    /// never reported as an arm or a disarm.
    ///
    /// The panel reports a user number, never a code. In the messages captured on one PowerSeries Neo a disarm
    /// carried the number of the user whose code was used, from a keypad (method AccessCode) and from an ITv2
    /// command with a code (method FunctionKey) alike; an arm by an ITv2 command and a one-touch arm at a keypad
    /// carried user 0, which is reported as no user.
    /// </summary>
    public sealed class ArmDisarmEventService
    {
        public const string Disarm = "disarm";
        public const string ArmAway = "arm_away";
        public const string ArmHome = "arm_home";
        public const string ArmNight = "arm_night";
        /// <summary>UserArm: an arm notification that names no mode (a second notification names it).</summary>
        public const string Arm = "arm";
        public const string Other = "other";

        public const string AccessCodeMethod = "access_code";
        public const string FunctionKeyMethod = "function_key";

        private readonly IPanelStateService _panelState;

        public ArmDisarmEventService(IPanelStateService panelState)
        {
            _panelState = panelState;
        }

        public event EventHandler<ArmDisarmEventArgs>? ArmDisarm;

        /// <summary>
        /// The action of an arm mode. Stay, Away and Night are the modes <see cref="PartitionArmingService"/> names
        /// an armed status for; every other mode, also one the enum does not define, is "other" (the event still
        /// carries the mode's name).
        /// </summary>
        public static string ActionOf(ArmingMode mode) => mode switch
        {
            ArmingMode.Disarm => Disarm,
            ArmingMode.AwayArm or ArmingMode.AwayArmWithNoEntryDelay => ArmAway,
            ArmingMode.StayArm or ArmingMode.StayArmWithNoEntryDelay => ArmHome,
            ArmingMode.NightArm or ArmingMode.NightArmWithNoEntryDelay => ArmNight,
            ArmingMode.UserArm => Arm,
            _ => Other,
        };

        /// <summary>The method in snake_case, or null for a value that names no method (0, or an undefined one).</summary>
        public static string? MethodOf(NotificationArmDisarm.ArmDisarmMethod method) => method switch
        {
            NotificationArmDisarm.ArmDisarmMethod.AccessCode => AccessCodeMethod,
            NotificationArmDisarm.ArmDisarmMethod.FunctionKey => FunctionKeyMethod,
            _ => null,
        };

        /// <summary>The event of a notification; the user's name is looked up in the session's state.</summary>
        public ArmDisarmEvent Describe(string sessionId, NotificationArmDisarm message, DateTime receivedAtUtc)
        {
            int? user = message.UserId > 0 ? message.UserId : null;
            var label = user is { } number ? _panelState.GetSession(sessionId)?.FindUserLabel(number) : null;

            return new ArmDisarmEvent(
                sessionId,
                message.Partition,
                ActionOf(message.ArmMode),
                message.ArmMode.ToString(),
                MethodOf(message.Method),
                user,
                label,
                receivedAtUtc);
        }

        /// <summary>Announces the event of a notification to the subscribers.</summary>
        public ArmDisarmEvent Report(string sessionId, NotificationArmDisarm message, DateTime receivedAtUtc)
        {
            var armDisarm = Describe(sessionId, message, receivedAtUtc);
            ArmDisarm?.Invoke(this, new ArmDisarmEventArgs { Event = armDisarm });
            return armDisarm;
        }
    }
}
