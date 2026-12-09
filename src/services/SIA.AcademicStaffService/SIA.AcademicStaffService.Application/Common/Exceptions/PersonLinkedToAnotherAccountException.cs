using SIA.BuildingBlocks.Application.Exceptions;

namespace SIA.AcademicStaffService.Application.Common.Exceptions;

/// <summary>
/// Se pidió desvincular una cuenta, pero la persona está vinculada con otra (PLAN-11, regla 19).
/// </summary>
public sealed class PersonLinkedToAnotherAccountException : ConflictException
{
    public PersonLinkedToAnotherAccountException(Guid personId, Guid userId)
        : base($"La persona con Id {personId} no está vinculada con la cuenta {userId}.")
    {
    }
}
