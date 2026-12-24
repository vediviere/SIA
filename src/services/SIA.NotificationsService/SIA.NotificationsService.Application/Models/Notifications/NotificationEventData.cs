namespace SIA.NotificationsService.Application.Models.Notifications;

public sealed record NotificationEventData(
    Guid EventId,
    string EventType,
    string SourceService,
    Guid TenantId,
    Guid CorrelationId,
    DateTime OccurredAtUtc,
    Guid ProposalId,
    Guid EducationalProgramId,
    Guid AcademicPeriodId,
    Guid DivisionHeadId,
    int Version,
    string Message);
