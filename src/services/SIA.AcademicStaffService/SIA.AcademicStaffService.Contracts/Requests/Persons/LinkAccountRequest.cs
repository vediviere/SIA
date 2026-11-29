namespace SIA.AcademicStaffService.Contracts.Requests.Persons;

public sealed record LinkAccountRequest
{
    public required Guid UserId { get; init; }
}
