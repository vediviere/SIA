using SIA.BuildingBlocks.Application.Exceptions;

namespace SIA.AcademicStaffService.Application.Common.Exceptions;

public sealed class PersonConcurrencyConflictException : ConflictException
{
    public PersonConcurrencyConflictException(Guid personId)
        : base($"La persona con Id {personId} fue modificada por otra operación. Vuelve a consultarla e intenta de nuevo.")
    {
    }
}
