using SIA.BuildingBlocks.Application.Exceptions;

namespace SIA.AcademicStaffService.Application.Common.Exceptions;

public sealed class UserAlreadyLinkedException : ConflictException
{
    public UserAlreadyLinkedException(Guid userId)
            : base($"La cuenta con Id {userId} ya está vinculada con otra persona.")
    {
    }
}
