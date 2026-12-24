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

    /// <summary>
    /// Applies an active division-head mapping to matching pending notifications.
    /// The caller persists the changes in the same unit of work as the reference event.
    /// </summary>
    Task ResolvePendingForDivisionHeadAsync(
        Guid tenantId,
        Guid divisionHeadId,
        Guid personId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Applies an active person-account mapping to matching pending notifications.
    /// The caller persists the changes in the same unit of work as the reference event.
    /// </summary>
    Task ResolvePendingForPersonAsync(
        Guid tenantId,
        Guid personId,
        Guid userId,
        bool isActive,
        CancellationToken cancellationToken);
}
