namespace SIA.IdentityService.Contracts.Responses.Users;

public sealed record LinkStaffProfileResponse
{
    public required Guid UserId { get; init; }

    public required Guid PersonId { get; init; }

    public required bool Linked { get; init; }
}
