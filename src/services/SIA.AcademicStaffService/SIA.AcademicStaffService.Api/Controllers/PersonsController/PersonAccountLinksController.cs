using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIA.AcademicStaffService.Api.Security;
using SIA.AcademicStaffService.Application.Interfaces;
using SIA.AcademicStaffService.Application.UseCases.Persons;
using SIA.AcademicStaffService.Contracts.Requests.Persons;
using SIA.AcademicStaffService.Contracts.Responses.Persons;

namespace SIA.AcademicStaffService.Api.Controllers.PersonsController;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.UsersManage)]
[Authorize(Policy = AuthorizationPolicies.IdentityServiceKey)]
[Route("api/internal/persons")]
public sealed class PersonAccountLinksController : ControllerBase
{
    private readonly LinkAccountUseCase _useCase;
    private readonly ITenantContext _tenantContext;

    public PersonAccountLinksController(LinkAccountUseCase useCase, ITenantContext tenantContext)
    {
        _useCase = useCase;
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
        var response = await _useCase.ExecuteAsync(
            _tenantContext.TenantId,
            personId,
            request,
            cancellationToken);

        return Ok(response);
    }
}
