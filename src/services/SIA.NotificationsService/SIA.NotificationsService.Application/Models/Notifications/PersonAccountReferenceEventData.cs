
namespace SIA.NotificationsService.Application.Models.Notifications;

public sealed record PersonAccountReferenceEventData(
    Guid EventId,
    Guid CorrelationId,
    Guid TenantId,
    Guid PersonId,
    Guid UserId,
    DateTime OccurredAtUtc,
    string EventType,
    string SourceService,
    bool IsActive);
