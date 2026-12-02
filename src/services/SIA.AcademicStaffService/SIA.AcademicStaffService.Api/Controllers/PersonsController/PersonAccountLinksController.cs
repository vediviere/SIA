using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIA.AcademicStaffService.Api.Http;
using SIA.AcademicStaffService.Api.Security;
using SIA.AcademicStaffService.Application.Interfaces;
using SIA.AcademicStaffService.Application.UseCases.Persons;
using SIA.AcademicStaffService.Contracts.Requests.Persons;
using SIA.AcademicStaffService.Contracts.Responses.Persons;

namespace SIA.AcademicStaffService.Api.Controllers.PersonsController;

/// <summary>
/// Vínculo entre la cuenta institucional y la persona (PLAN-11, sección 8.2). Solo lo llama IdentityService con el
/// token del administrador y <c>X-Service-Key</c> (ADR-02).
/// </summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.UsersManage)]
[Authorize(Policy = AuthorizationPolicies.IdentityServiceKey)]
[Route("api/internal/persons")]
public sealed class PersonAccountLinksController : ControllerBase
{
    private readonly LinkAccountUseCase _linkUseCase;
    private readonly UnlinkAccountUseCase _unlinkUseCase;
    private readonly ITenantContext _tenantContext;

    public PersonAccountLinksController(
        LinkAccountUseCase linkUseCase,
        UnlinkAccountUseCase unlinkUseCase,
        ITenantContext tenantContext)
    {
        _linkUseCase = linkUseCase;
        _unlinkUseCase = unlinkUseCase;
        _tenantContext = tenantContext;
    }

    [HttpPut("{personId:guid}/account-link")]
    [ProducesResponseType(typeof(LinkAccountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LinkAccountResponse>> LinkAccount(
        [FromRoute] Guid personId,
        [FromBody] LinkAccountRequest request,
        CancellationToken cancellationToken)
    {
        var correlationId = HttpContext.UseCorrelationId();

        var response = await _linkUseCase.ExecuteAsync(
            _tenantContext.TenantId,
            personId,
            request,
            HttpContext.GetRequiredUserId(),
            correlationId,
            cancellationToken);

        return Ok(response);
    }

    [HttpDelete("{personId:guid}/account-link/{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UnlinkAccount(
        [FromRoute] Guid personId,
        [FromRoute] Guid userId,
        CancellationToken cancellationToken)
    {
        var correlationId = HttpContext.UseCorrelationId();

        await _unlinkUseCase.ExecuteAsync(
            _tenantContext.TenantId,
            personId,
            userId,
            HttpContext.GetRequiredUserId(),
            correlationId,
            cancellationToken);

        return NoContent();
    }
}
