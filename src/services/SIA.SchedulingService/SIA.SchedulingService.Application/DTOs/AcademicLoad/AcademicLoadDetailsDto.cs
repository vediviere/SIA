using SIA.SchedulingService.Contracts.IntegrationEvents.AcademicLoadProposal;

namespace SIA.SchedulingService.Application.DTOs.AcademicLoad;

public sealed record AcademicLoadDetailsDto
{
    public required Guid AcademicLoadId { get; init; }
    public required Guid TeacherId { get; init; }
    public required int ClassHours { get; init; }
    public required int SupportHours { get; init; }
    public required bool Status { get; init; }

    public IReadOnlyList<OfficializedAcademicOfferingItem> AcademicOfferings { get; init; } = [];

    public IReadOnlyList<OfficializedTeachingSupportItem> TeachingSupportHours { get; init; } = [];
}
