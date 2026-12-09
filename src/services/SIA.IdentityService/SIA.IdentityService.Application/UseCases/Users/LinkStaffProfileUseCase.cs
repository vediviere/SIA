using SIA.IdentityService.Application.Common.Exceptions;
using SIA.IdentityService.Application.Interfaces.DataStores;
using SIA.IdentityService.Application.Interfaces.ExternalServices;
using SIA.IdentityService.Contracts.Enums;
using SIA.IdentityService.Contracts.Requests.Users;
using SIA.IdentityService.Contracts.Responses.Users;
using SIA.IdentityService.Domain.Enums;

namespace SIA.IdentityService.Application.UseCases.Users;

public sealed class LinkStaffProfileUseCase
{
    private static readonly HashSet<string> StaffRoleCodes = new(StringComparer.Ordinal)
    {
        nameof(RoleCode.Teacher),
        nameof(RoleCode.Coordinator),
        nameof(RoleCode.DivisionHead)
    };

    private readonly IUserDataStore _userDataStore;
    private readonly IRoleDataStore _roleDataStore;
    private readonly IAcademicStaffClient _academicStaffClient;

    public LinkStaffProfileUseCase(IUserDataStore userDataStore, IRoleDataStore roleDataStore, IAcademicStaffClient academicStaffClient)
    {
        _userDataStore = userDataStore;
        _roleDataStore = roleDataStore;
        _academicStaffClient = academicStaffClient;
    }

    public async Task<LinkStaffProfileResponse> ExecuteAsync(Guid userId, LinkStaffProfileRequest request, Guid tenantId, Guid correlationId, CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("El usuario es obligatorio.", nameof(userId));
        }

        if (request.PersonId == Guid.Empty)
        {
            throw new ArgumentException("La persona es obligatoria.", nameof(request.PersonId));
        }

        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("La institución es obligatoria.", nameof(tenantId));
        }

        if (correlationId == Guid.Empty)
        {
            throw new ArgumentException("El identificador de correlación es obligatorio.", nameof(correlationId));
        }

        var user = await _userDataStore.GetUserByIdAsync(userId, cancellationToken);

        if (user is null || user.TenantId != tenantId)
        {
            throw new UserNotFoundException();
        }

        if (user.Status != UserStatus.Active)
        {
            throw new StaffLinkAccountNotActiveException();
        }

        var activeRoles = await _roleDataStore.GetActiveRolesAsync(user.Id, cancellationToken);
        var hasStaffRole = activeRoles.Any(role => StaffRoleCodes.Contains(role.Code));

        if (!hasStaffRole)
        {
            throw new StaffRoleRequiredException();
        }

        return await _academicStaffClient.LinkAccountAsync(
            request.PersonId,
            user.Id,
            user.Email,
            correlationId,
            cancellationToken);
    }
}
