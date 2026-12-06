using DSC.TLink.ITv2.MediatR;
using DSC.TLink.ITv2.Messages;
using MediatR;

namespace NeoHub.Services.Handlers
{
    /// <summary>
    /// Reports every arm and disarm notification as an event (<see cref="ArmDisarmEventService"/>). Separate from
    /// <see cref="ArmDisarmNotificationHandler"/>, which keeps the partition status: neither depends on the other,
    /// and nothing is thrown from here, so the status handling runs whatever happens to the event.
    /// </summary>
    public class ArmDisarmEventNotificationHandler
        : INotificationHandler<SessionNotification<NotificationArmDisarm>>
    {
        private readonly ArmDisarmEventService _events;
        private readonly ILogger<ArmDisarmEventNotificationHandler> _logger;

        public ArmDisarmEventNotificationHandler(
            ArmDisarmEventService events,
            ILogger<ArmDisarmEventNotificationHandler> logger)
        {
            _events = events;
            _logger = logger;
        }

        public Task Handle(
            SessionNotification<NotificationArmDisarm> notification,
            CancellationToken cancellationToken)
        {
            try
            {
                _events.Report(notification.SessionId, notification.MessageData, notification.ReceivedAt);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Arm/disarm event not reported (Session: {SessionId})", notification.SessionId);
            }

            return Task.CompletedTask;
        }
    }
}
