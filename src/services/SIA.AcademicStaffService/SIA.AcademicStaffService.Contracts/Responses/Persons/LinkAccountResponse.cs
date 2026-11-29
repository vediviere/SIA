namespace SIA.AcademicStaffService.Contracts.Responses.Persons;

public sealed record LinkAccountResponse
{
    public required Guid PersonId { get; init; }

    public required Guid UserId { get; init; }

    public required bool Linked { get; init; }
}
