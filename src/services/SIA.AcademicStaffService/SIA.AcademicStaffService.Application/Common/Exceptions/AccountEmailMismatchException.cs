using SIA.BuildingBlocks.Application.Exceptions;

namespace SIA.AcademicStaffService.Application.Common.Exceptions;

/// <summary>
/// El correo de la cuenta no coincide con el de la persona (PLAN-11, regla 8). El mensaje no incluye correos
/// (regla 28).
/// </summary>
public sealed class AccountEmailMismatchException : ConflictException
{
    public AccountEmailMismatchException(Guid personId)
        : base($"El correo de la cuenta no coincide con el de la persona con Id {personId}.")
    {
    }
}
