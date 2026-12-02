using SIA.BuildingBlocks.Application.Exceptions;

namespace SIA.AcademicStaffService.Application.Common.Exceptions;

public sealed class StaffProfileNotFoundException : NotFoundException
{
    public StaffProfileNotFoundException()
        : base("No se encontró un perfil académico activo vinculado con la cuenta autenticada.")
    {
    }
}
