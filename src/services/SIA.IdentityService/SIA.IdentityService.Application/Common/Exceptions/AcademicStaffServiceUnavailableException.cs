using SIA.BuildingBlocks.Application.Exceptions;

namespace SIA.IdentityService.Application.Common.Exceptions;

public sealed class AcademicStaffServiceUnavailableException : ConflictException
{
    public AcademicStaffServiceUnavailableException()
        : base("No fue posible realizar la vinculación con AcademicStaffService.")
    {
    }
}
