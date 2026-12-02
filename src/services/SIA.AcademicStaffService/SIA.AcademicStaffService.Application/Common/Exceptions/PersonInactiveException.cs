using SIA.BuildingBlocks.Application.Exceptions;

namespace SIA.AcademicStaffService.Application.Common.Exceptions;

/// <summary>
/// Solo se vincula una cuenta con una persona activa (PLAN-11, regla 7).
/// </summary>
public sealed class PersonInactiveException : ConflictException
{
    public PersonInactiveException(Guid personId)
        : base($"La persona con Id {personId} está inactiva; no se puede vincular con una cuenta.")
    {
    }
}
