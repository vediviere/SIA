namespace SIA.AcademicStaffService.Contracts.Responses.StaffProfiles;

public sealed record StaffProfileResponse
{
    public required Guid UserId { get; init; }

    public required Guid PersonId { get; init; }

    public Guid? TeacherId { get; init; }

    public Guid? CoordinatorId { get; init; }

    public required IReadOnlyCollection<Guid> DivisionHeadIds { get; init; }
}
