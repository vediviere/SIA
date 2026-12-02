using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using SIA.AcademicStaffService.Application.Interfaces;
using SIA.AcademicStaffService.Application.UseCases.StaffProfiles;
using SIA.AcademicStaffService.Contracts.Responses.StaffProfiles;

namespace SIA.AcademicStaffService.Api.Controllers.StaffProfile;

[ApiController]
[Authorize]
[Route("api/internal/staff-profiles")]
public sealed class StaffProfilesController : ControllerBase
{
    private readonly GetCurrentStaffProfileUseCase _getCurrentStaffProfileUseCase;
    private readonly ITenantContext _tenantContext;

    public StaffProfilesController(GetCurrentStaffProfileUseCase getCurrentStaffProfileUseCase, ITenantContext tenantContext)
    {
        _getCurrentStaffProfileUseCase = getCurrentStaffProfileUseCase;
        _tenantContext = tenantContext;
    }

    [HttpGet("me")]
    [ProducesResponseType(typeof(StaffProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StaffProfileResponse>> GetCurrentProfile(CancellationToken cancellationToken)
    {
        var profile = await _getCurrentStaffProfileUseCase.ExecuteAsync(
            _tenantContext.TenantId,
            GetAuthenticatedUserId(),
            cancellationToken);

        return Ok(profile);
    }

    private Guid GetAuthenticatedUserId()
    {
        var userIdValue = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

        if (!Guid.TryParse(userIdValue, out var userId) || userId == Guid.Empty)
        {
            throw new UnauthorizedAccessException("El identificador del usuario autenticado no es válido.");
        }

        return userId;
    }
}
