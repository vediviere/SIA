using SIA.BuildingBlocks.Application.Exceptions;

namespace SIA.IdentityService.Application.Common.Exceptions;

public sealed class StaffLinkAccountNotActiveException : ConflictException
{
    public StaffLinkAccountNotActiveException()
        : base("La cuenta debe estar activa para vincularse con un perfil de personal académico.")
    {
    }
}
