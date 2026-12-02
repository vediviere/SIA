using SIA.BuildingBlocks.Application.Exceptions;

namespace SIA.IdentityService.Application.Common.Exceptions;

public sealed class AcademicStaffServiceUnavailableException : ServiceUnavailableException
{
    public AcademicStaffServiceUnavailableException()
        : base("AcademicStaffService no respondió a tiempo o no está disponible. El cambio pudo haberse aplicado; reintentar la operación es seguro.")
    {
    }
}
