namespace SIA.SchedulingService.Contracts.IntegrationEvents.AcademicLoadProposal;

public sealed record AcademicLoadOfficializedIntegrationEvent
{
    public required Guid EventId { get; init; }
    public required Guid CorrelationId { get; init; }
    public required DateTime OccurredAtUtc { get; init; }
    public required Guid TenantId { get; init; }
    public required Guid AcademicLoadId { get; init; }
    public required Guid ProposalId { get; init; }
    public required Guid TeacherId { get; init; }
    public required Guid EducationalProgramId { get; init; }
    public required Guid AcademicPeriodId { get; init; }
    public required Guid DivisionHeadId { get; init; }
    public required int ClassHours { get; init; }
    public required int SupportHours { get; init; }
    public required bool Status { get; init; }
    public required int AcademicLoadVersion { get; init; }
    public int Version { get; init; } = 1;

    public IReadOnlyList<OfficializedAcademicOfferingItem> AcademicOfferings { get; init; } = [];

    public IReadOnlyList<OfficializedTeachingSupportItem> TeachingSupportHours { get; init; } = [];
}

public sealed record OfficializedAcademicOfferingItem
{
    public required Guid SubjectId { get; init; }
    public required string GroupName { get; init; }
    public required int ClassHours { get; init; }
}

public sealed record OfficializedTeachingSupportItem
{
    public required Guid ActivityId { get; init; }
    public required string Activity { get; init; }
    public required int AssignedHours { get; init; }
    public required string Observation { get; init; }
}

