using SIA.NotificationsService.Application.Models.Notifications;

namespace SIA.NotificationsService.Application.Interfaces.DataStores;

public interface IDivisionHeadReferenceStore
{
    Task<bool> SaveAsync(DivisionHeadReferenceEventData eventData, CancellationToken cancellationToken);
}
