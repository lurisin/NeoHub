using DSC.TLink.ITv2.Enumerations;
using DSC.TLink.Serialization;

namespace DSC.TLink.ITv2.Messages
{
    /// <summary>
    /// Notification_Entry_Delay (0x0231): the entry delay of a partition started, reached its last seconds, or ended.
    ///
    /// Layout <c>[CompactInt partition][flags][CompactInt seconds]</c>, inferred from the messages captured on a
    /// PowerSeries Neo (it is not documented anywhere): <c>01-01-01-01-2D</c> when a delay door was opened while armed
    /// (45 seconds), <c>01-01-03-01-0A</c> 35 seconds later (10 seconds left) and <c>01-01-00-01-00</c> when the delay
    /// expired. No message was sent when the partition was disarmed during the delay.
    ///
    /// The flags are not those of <see cref="NotificationExitDelay.ExitDelayFlags"/>: the exit delay sent 0x81, 0x85 and
    /// 0x00 for the same three moments. See <see cref="EntryDelay"/> for how they are read.
    ///
    /// The payload is kept as received and parsed by <see cref="TryParse"/>.
    /// </summary>
    [ITv2Command(ITv2Command.Notification_Entry_Delay)]
    public sealed record NotificationEntryDelay : IMessageData
    {
        public byte[] Payload { get; init; } = Array.Empty<byte>();

        /// <summary>
        /// Parses <see cref="Payload"/>: exactly a CompactInt partition, one flags byte and a CompactInt number of
        /// seconds, with no byte after it. False otherwise.
        /// </summary>
        public bool TryParse(out EntryDelay delay)
        {
            delay = default;
            int offset = 0;
            if (!CompactIntegerSerializer.TryReadInt32(Payload, ref offset, out var partition) || offset >= Payload.Length)
                return false;

            var flags = Payload[offset++];
            if (!CompactIntegerSerializer.TryReadInt32(Payload, ref offset, out var seconds) || offset != Payload.Length)
                return false;

            delay = new EntryDelay(partition, flags, seconds);
            return true;
        }
    }

    /// <summary>
    /// A parsed <see cref="NotificationEntryDelay"/>. Of the flags only two things are used, both inferred from the
    /// captured messages:
    /// <list type="bullet">
    /// <item>the delay has ended when the flags are 00 and no seconds are left (<see cref="Ended"/>); any other
    /// message is a running delay;</item>
    /// <item>bit 0x02 was set only in the message for the last 10 seconds (<see cref="Urgent"/>). The exit delay
    /// uses 0x04 for that.</item>
    /// </list>
    /// Bit 0x01 was set in both messages of a running delay. It may mean "active" or, as in the exit delay's flags,
    /// "audible": the captures cannot tell, so it gets no name here.
    /// </summary>
    public readonly record struct EntryDelay(int Partition, byte Flags, int Seconds)
    {
        public const byte UrgentFlag = 0x02;

        public bool Ended => Flags == 0 && Seconds <= 0;

        public bool Urgent => (Flags & UrgentFlag) != 0;
    }
}
