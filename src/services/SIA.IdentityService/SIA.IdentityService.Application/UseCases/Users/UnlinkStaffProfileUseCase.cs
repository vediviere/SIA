using SIA.IdentityService.Application.Common.Exceptions;
using SIA.IdentityService.Application.Interfaces.DataStores;
using SIA.IdentityService.Application.Interfaces.ExternalServices;

namespace SIA.IdentityService.Application.UseCases.Users;

public sealed class UnlinkStaffProfileUseCase
{
    private readonly IUserDataStore _userDataStore;
    private readonly IAcademicStaffClient _academicStaffClient;

    public UnlinkStaffProfileUseCase(IUserDataStore userDataStore, IAcademicStaffClient academicStaffClient)
    {
        _userDataStore = userDataStore;
        _academicStaffClient = academicStaffClient;
    }

    /// <summary>
    /// Desvincula la cuenta de la persona. No exige cuenta activa, rol de staff ni persona activa (PLAN-11, regla 15).
    /// </summary>
    public async Task ExecuteAsync(Guid userId, Guid personId, Guid tenantId, Guid correlationId, CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("El usuario es obligatorio.", nameof(userId));
        }

        if (personId == Guid.Empty)
        {
            throw new ArgumentException("La persona es obligatoria.", nameof(personId));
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

        await _academicStaffClient.UnlinkAccountAsync(personId, user.Id, correlationId, cancellationToken);
    }
}
