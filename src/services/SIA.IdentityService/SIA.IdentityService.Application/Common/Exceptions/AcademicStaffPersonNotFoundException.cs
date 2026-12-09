using SIA.BuildingBlocks.Application.Exceptions;

namespace SIA.IdentityService.Application.Common.Exceptions;

public sealed class AcademicStaffPersonNotFoundException : NotFoundException
{
    public AcademicStaffPersonNotFoundException()
        : base("No se encontró la persona solicitada dentro de la institución.")
    {
    }
}
