using SIA.BuildingBlocks.Application.Exceptions;

namespace SIA.IdentityService.Application.Common.Exceptions;

public sealed class StaffRoleRequiredException : ConflictException
{
    public StaffRoleRequiredException()
        : base("La cuenta debe tener al menos un rol de personal académico activo.")
    {
    }
}
