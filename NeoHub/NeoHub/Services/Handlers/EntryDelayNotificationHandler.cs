using DSC.TLink.Extensions;
using DSC.TLink.ITv2.MediatR;
using DSC.TLink.ITv2.Messages;
using MediatR;

namespace NeoHub.Services.Handlers
{
    /// <summary>
    /// Handles entry delay notifications from the panel (0x0231): Pending while the delay runs, with its seconds
    /// and urgency (<see cref="PartitionArmingService"/>). A payload that does not fit the inferred layout is logged
    /// at Information with its hex and ignored.
    /// </summary>
    public class EntryDelayNotificationHandler
        : INotificationHandler<SessionNotification<NotificationEntryDelay>>
    {
        private readonly IPanelStateService _service;
        private readonly PartitionArmingService _arming;
        private readonly ILogger<EntryDelayNotificationHandler> _logger;

        public EntryDelayNotificationHandler(
            IPanelStateService service,
            PartitionArmingService arming,
            ILogger<EntryDelayNotificationHandler> logger)
        {
            _service = service;
            _arming = arming;
            _logger = logger;
        }

        public Task Handle(
            SessionNotification<NotificationEntryDelay> notification,
            CancellationToken cancellationToken)
        {
            var message = notification.MessageData;
            var sessionId = notification.SessionId;

            if (!message.TryParse(out var delay))
            {
                _logger.LogInformation("Ignoring an entry delay notification that does not fit the expected layout: {Payload}",
                    new HexBytes(message.Payload));
                return Task.CompletedTask;
            }

            _logger.LogInformation(
                "Entry delay notification: Partition={Partition}, Seconds={Seconds}s, Flags=0x{Flags:X2}, Ended={Ended}, Urgent={Urgent} (Session: {SessionId})",
                delay.Partition, delay.Seconds, delay.Flags, delay.Ended, delay.Urgent, sessionId);

            var partition = _arming.ApplyEntryDelay(sessionId, delay, _logger);
            if (partition is null)
                return Task.CompletedTask;

            partition.LastUpdated = notification.ReceivedAt;

            // Announced also when only the seconds or the urgency changed. Never recreates a partition or session
            // that was removed meanwhile.
            _service.TryUpdatePartition(sessionId, partition);

            return Task.CompletedTask;
        }
    }
}
