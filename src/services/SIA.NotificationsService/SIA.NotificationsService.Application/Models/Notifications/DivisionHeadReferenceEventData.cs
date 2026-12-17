namespace SIA.NotificationsService.Application.Models.Notifications;

public sealed record DivisionHeadReferenceEventData(
    Guid EventId,
    string EventType,
    string SourceService,
    Guid TenantId,
    Guid CorrelationId,
    Guid DivisionHeadId,
    Guid PersonId,
    DateTime OccurredAtUtc);
