using DSC.TLink.ITv2.MediatR;
using DSC.TLink.ITv2.Messages;
using MediatR;
using NeoHub.Services.Models;

namespace NeoHub.Services.Handlers
{
    /// <summary>
    /// Handles exit delay notifications from the panel and updates partition state: Arming while the delay runs
    /// and until the panel has told the arm mode after it (<see cref="PartitionArmingService"/>).
    /// </summary>
    public class ExitDelayNotificationHandler
        : INotificationHandler<SessionNotification<NotificationExitDelay>>
    {
        private readonly IPanelStateService _service;
        private readonly ILogger<ExitDelayNotificationHandler> _logger;
        private readonly PartitionArmingService _arming;

        public ExitDelayNotificationHandler(
            IPanelStateService service,
            ILogger<ExitDelayNotificationHandler> logger,
            PartitionArmingService arming)
        {
            _service = service;
            _logger = logger;
            _arming = arming;
        }

        public Task Handle(
            SessionNotification<NotificationExitDelay> notification,
            CancellationToken cancellationToken)
        {
            var msg = notification.MessageData;
            var sessionId = notification.SessionId;

            _logger.LogInformation(
                "Exit delay notification: Partition={Partition}, Duration={Duration}s, Active={Active}, Audible={Audible}, Urgent={Urgent} (Session: {SessionId})",
                msg.Partition, msg.DurationInSeconds, msg.IsActive, msg.AudibleDelay, msg.IsUrgent, sessionId);

            var partition = _service.GetPartition(sessionId, (byte)msg.Partition)
                ?? new PartitionState { PartitionNumber = (byte)msg.Partition };

            _arming.ApplyExitDelay(sessionId, partition, msg);

            partition.LastUpdated = notification.ReceivedAt;

            _service.UpdatePartition(sessionId, partition);

            return Task.CompletedTask;
        }
    }
}
