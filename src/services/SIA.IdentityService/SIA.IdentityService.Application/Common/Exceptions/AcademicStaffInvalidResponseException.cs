using SIA.BuildingBlocks.Application.Exceptions;

namespace SIA.IdentityService.Application.Common.Exceptions;

public sealed class AcademicStaffInvalidResponseException : BadGatewayException
{
    public AcademicStaffInvalidResponseException()
        : base("AcademicStaffService respondió de forma inesperada. La incidencia quedó registrada.")
    {
    }
}
