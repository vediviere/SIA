using SIA.BuildingBlocks.Application.Exceptions;

namespace SIA.AcademicStaffService.Application.Common.Exceptions;

public sealed class PersonAlreadyLinkedException : ConflictException
{
    public PersonAlreadyLinkedException(Guid personId)
            : base($"La persona con Id {personId} ya está vinculada con otra cuenta.")
    {
    }
}
