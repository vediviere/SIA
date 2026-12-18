using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIA.TeacherBff.Clients.Scheduling;
using SIA.TeacherBff.Clients.Staff;
using SIA.TeacherBff.Configuration;
using SIA.TeacherBff.Contracts.AcademicLoad;
using SIA.TeacherBff.Infrastructure.Errors;
using SIA.TeacherBff.Infrastructure.Tenancy;

namespace SIA.TeacherBff.Controllers.AcademicLoad;

[Authorize(Roles = TeacherRole)]
[ApiController]
[Route("academic-load/approved")]
public sealed class TeacherAcademicLoadController(
    ITenantContext tenantContext,
    IStaffProfileClient staffProfileClient,
    ISchedulingClient schedulingClient) : ControllerBase
{
    private const string TeacherRole = "Teacher";

    [HttpGet("{academicPeriodId:guid}")]
    [ProducesResponseType(typeof(IReadOnlyList<ApprovedAcademicLoadResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IReadOnlyList<ApprovedAcademicLoadResponse>>> GetApprovedAsync(
        [FromRoute] Guid academicPeriodId,
        CancellationToken cancellationToken)
    {
        _ = tenantContext.TenantId;

        var teacherId = await staffProfileClient.GetCurrentTeacherIdAsync(cancellationToken);
        if (teacherId is null || teacherId == Guid.Empty)
        {
            throw new InternalException(ServiceConfig.Staff, HttpStatusCode.NotFound);
        }

        var items = await schedulingClient.GetApprovedAcademicLoadAsync(academicPeriodId, cancellationToken);

        var response = items
            .Where(item => item.TeacherId == teacherId.Value)
            .Select(item => new ApprovedAcademicLoadResponse(
                item.AcademicLoadId,
                item.AcademicPeriodId,
                item.ClassHours,
                item.SupportHours))
            .ToList();

        return Ok(response);
    }
}
