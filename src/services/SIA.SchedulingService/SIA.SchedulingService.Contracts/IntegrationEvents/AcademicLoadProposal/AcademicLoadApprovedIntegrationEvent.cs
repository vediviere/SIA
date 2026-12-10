namespace SIA.SchedulingService.Contracts.IntegrationEvents.AcademicLoadProposal;

public sealed record AcademicLoadApprovedIntegrationEvent
{
    public required Guid EventId { get; init; }
    public required Guid CorrelationId { get; init; }
    public required DateTime OccurredAtUtc { get; init; }
    public required Guid TenantId { get; init; }
    public required Guid ProposalId { get; init; }
    public required Guid EducationalProgramId { get; init; }
    public required Guid AcademicPeriodId { get; init; }
    public required Guid DivisionHeadId { get; init; }
    public int Version { get; init; } = 1;
    public IReadOnlyList<ApprovedAcademicLoadItem> AcademicLoads { get; init; } = [];

}

public sealed record ApprovedAcademicLoadItem
{
    public required Guid AcademicLoadId { get; init; }
    public required Guid TeacherId { get; init; }
    public required int ClassHours { get; init; }
    public required int SupportHours { get; init; }
    public required bool Status { get; init; }
}