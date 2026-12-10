using SIA.NotificationsService.Application.Models.Notifications;

namespace SIA.NotificationsService.Application.Interfaces.DataStores;

public interface INotificationStore
{
    /// <summary>
    /// Checks whether an event with the given functional EventId exists in either persistence table.
    /// </summary>
    Task<bool> WasProcessedAsync(Guid eventId, CancellationToken cancellationToken);

    /// <summary>
    /// Persists the notification record and processed Inbox entry atomically.
    /// Returns true when newly persisted, or false when the EventId was already persisted.
    /// </summary>
    Task<bool> SaveAsync(NotificationEventData eventData, CancellationToken cancellationToken);
}
