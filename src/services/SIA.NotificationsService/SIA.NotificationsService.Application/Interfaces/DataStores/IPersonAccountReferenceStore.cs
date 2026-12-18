
using SIA.NotificationsService.Application.Models.Notifications;

namespace SIA.NotificationsService.Application.Interfaces.DataStores;

public interface IPersonAccountReferenceStore
{
    Task<bool> SaveAsync(
        PersonAccountReferenceEventData eventData,
        CancellationToken cancellationToken);
}
