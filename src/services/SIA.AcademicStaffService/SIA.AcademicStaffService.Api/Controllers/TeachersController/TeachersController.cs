using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIA.AcademicStaffService.Application.DTOs.Teacher;
using SIA.AcademicStaffService.Application.Interfaces;
using SIA.AcademicStaffService.Application.Interfaces.Queries;
using SIA.AcademicStaffService.Application.UseCases.Teachers;
using SIA.AcademicStaffService.Contracts.Requests.Teacher;
using SIA.AcademicStaffService.Contracts.Responses.Teacher;
using SIA.AcademicStaffService.Contracts.Responses.TeacherCompetency;
using System.Security.Claims;

namespace SIA.AcademicStaffService.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/teachers")]
public sealed class TeachersController : ControllerBase
{
    private readonly CreateTeacherUseCase _createTeacherUseCase;
    private readonly UpdateTeacherUseCase _updateTeacherUseCase;
    private readonly ActivateTeacherUseCase _activateTeacherUseCase;
    private readonly DeactivateTeacherUseCase _deactivateTeacherUseCase;
    private readonly ITeacherQueries _teacherQueries;
    private readonly ITenantContext _tenantContext;

    public TeachersController(
        CreateTeacherUseCase createTeacherUseCase,
        UpdateTeacherUseCase updateTeacherUseCase,
        ActivateTeacherUseCase activateTeacherUseCase,
        DeactivateTeacherUseCase deactivateTeacherUseCase,
        ITeacherQueries teacherQueries,
        ITenantContext tenantContext)
    {
        _createTeacherUseCase = createTeacherUseCase;
        _updateTeacherUseCase = updateTeacherUseCase;
        _activateTeacherUseCase = activateTeacherUseCase;
        _deactivateTeacherUseCase = deactivateTeacherUseCase;
        _teacherQueries = teacherQueries;
        _tenantContext = tenantContext;
    }

    [HttpGet("Filter")]
    [ProducesResponseType(typeof(IReadOnlyCollection<TeacherResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<TeacherResponse>>> SearchAsync([FromQuery] TeacherFilter filter, CancellationToken cancellationToken)
    {
        var secureFilter = new TeacherFilter
        {
            TenantId = _tenantContext.TenantId,
            PersonId = filter.PersonId,
            ContractType = filter.ContractType,
            Status = filter.Status,
            Page = filter.Page,
            PageSize = filter.PageSize
        };

        var teachers = await _teacherQueries.SearchAsync(secureFilter, cancellationToken);

        var response = teachers.Select(t => new TeacherResponse
        {
            Id = t.Id,
            TenantId = t.TenantId,
            PersonId = t.PersonId,
            ProfessionalProfile = t.ProfessionalProfile,
            ContractType = t.ContractType,
            ContractHours = t.ContractHours,
            Status = t.Status,
            CreatedAtUtc = t.CreatedAtUtc,
            UpdatedAtUtc = t.UpdatedAtUtc
        }).ToList();

        return Ok(response);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TeacherResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TeacherResponse>> GetByIdAsync([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId;
        var t = await _teacherQueries.GetByIdAsync(tenantId, id, cancellationToken);

        if (t == null)
        {
            return NotFound(new { message = $"No se encontró el profesor con Id {id}." });
        }

        var response = new TeacherResponse
        {
            Id = t.Id,
            TenantId = t.TenantId,
            PersonId = t.PersonId,
            ProfessionalProfile = t.ProfessionalProfile,
            ContractType = t.ContractType,
            ContractHours = t.ContractHours,
            Status = t.Status,
            CreatedAtUtc = t.CreatedAtUtc,
            UpdatedAtUtc = t.UpdatedAtUtc
        };

        return Ok(response);
    }

    [HttpPost]
    [ProducesResponseType(typeof(CreateTeacherResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CreateTeacherResponse>> CreateAsync([FromBody] CreateTeacherRequest request, CancellationToken cancellationToken)
    {
        var correlationId = ResolveCorrelationId();
        var tenantId = _tenantContext.TenantId;

        Response.Headers.Append("X-Correlation-Id", correlationId.ToString());

        var response = await _createTeacherUseCase.ExecuteAsync(tenantId, request, correlationId, cancellationToken);

        return StatusCode(StatusCodes.Status201Created, response);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(UpdateTeacherResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UpdateTeacherResponse>> UpdateAsync([FromRoute] Guid id, [FromBody] UpdateTeacherRequest request, CancellationToken cancellationToken)
    {
        var correlationId = ResolveCorrelationId();
        var tenantId = _tenantContext.TenantId;

        Response.Headers.Append("X-Correlation-Id", correlationId.ToString());

        var response = await _updateTeacherUseCase.ExecuteAsync(
            tenantId,
            id,
            request,
            correlationId,
            cancellationToken);

        return Ok(response);
    }

    [HttpPatch("{id:guid}/activate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ActivateAsync([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var correlationId = ResolveCorrelationId();
        var tenantId = _tenantContext.TenantId;

        Response.Headers.Append("X-Correlation-Id", correlationId.ToString());

        await _activateTeacherUseCase.ExecuteAsync(tenantId, id, correlationId, cancellationToken);

        return NoContent();
    }

    [HttpDelete("{id:guid}/deactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeactivateAsync([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var correlationId = ResolveCorrelationId();
        var tenantId = _tenantContext.TenantId;

        Response.Headers.Append("X-Correlation-Id", correlationId.ToString());

        await _deactivateTeacherUseCase.ExecuteAsync(tenantId, id, correlationId, cancellationToken);

        return NoContent();
    }

    [HttpGet("candidates")]
    [ProducesResponseType(typeof(IReadOnlyCollection<CandidateTeacherResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<CandidateTeacherResponse>>> GetCandidatesAsync(CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId;
        var teachers = await _teacherQueries.GetCandidatesAsync(
            new CandidateTeacherFilter { TenantId = tenantId },
            cancellationToken);

        var response = teachers.Select(teacher => new CandidateTeacherResponse
        {
            TeacherId = teacher.Id,
            ProfessionalProfile = teacher.ProfessionalProfile,
            ProgramId = teacher.ProgramId,
            ContractHours = teacher.ContractHours,
            Status = teacher.Status,
            Competencies = teacher.Competencies.Select(tc => new CreateTeacherCompetencyResponse
            {
                TeacherCompetencyId = tc.TeacherCompetencyId,
                TenantId = tenantId,
                TeacherId = teacher.Id,
                CompetencyId = tc.CompetencyId,
                Level = tc.Level,
                Stage = tc.Stage,
                Status = tc.Status,
                CreatedAtUtc = tc.CreatedAtUtc,
                CorrelationId = Guid.Empty
            }).ToList()
        }).ToList();

        return Ok(response);
    }

    [HttpGet("me")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Guid>> GetCurrentTeacherIdAsync(CancellationToken cancellationToken)
    {
        var email = User.FindFirst("email")?.Value ?? User.FindFirst(ClaimTypes.Email)?.Value;
        var teacherId = await _teacherQueries.GetTeacherIdByEmailAsync(_tenantContext.TenantId, email!, cancellationToken);

        if (teacherId is null)
            return NotFound();

        return Ok(teacherId.Value);
    }

    private Guid ResolveCorrelationId()
    {
        const string headerName = "X-Correlation-Id";

        if (Request.Headers.TryGetValue(headerName, out var headerValue) && Guid.TryParse(headerValue.FirstOrDefault(), out var correlationId))
        {
            return correlationId;
        }

        return Guid.NewGuid();
    }
}