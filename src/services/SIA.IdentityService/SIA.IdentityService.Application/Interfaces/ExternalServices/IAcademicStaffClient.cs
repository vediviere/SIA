using SIA.IdentityService.Contracts.Responses.Users;

namespace SIA.IdentityService.Application.Interfaces.ExternalServices;

public interface IAcademicStaffClient
{
    Task<LinkStaffProfileResponse> LinkAccountAsync(
        Guid personId,
        Guid userId,
        string email,
        Guid correlationId,
        CancellationToken cancellationToken);

    Task UnlinkAccountAsync(
        Guid personId,
        Guid userId,
        Guid correlationId,
        CancellationToken cancellationToken);
}
