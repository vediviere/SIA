namespace SIA.IdentityService.Contracts.Requests.Users;

public sealed record LinkStaffProfileRequest
{
    public required Guid PersonId { get; init; }
}
