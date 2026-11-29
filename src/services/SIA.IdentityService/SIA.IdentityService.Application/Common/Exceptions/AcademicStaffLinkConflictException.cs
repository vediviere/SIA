using SIA.BuildingBlocks.Application.Exceptions;

namespace SIA.IdentityService.Application.Common.Exceptions;

public sealed class AcademicStaffLinkConflictException : ConflictException
{
    public AcademicStaffLinkConflictException()
        : base("La cuenta o la persona ya pertenece a otro vínculo.")
    {
    }
}
