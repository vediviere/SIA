using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using SIA.AcademicStaffService.Application.Interfaces;
using SIA.AcademicStaffService.Application.Interfaces.Queries;
using SIA.AcademicStaffService.Contracts.Responses.StaffProfiles;

namespace SIA.AcademicStaffService.Api.Controllers.StaffProfile
{
    [ApiController]
    [Authorize]
    [Route("api/internal/staff-profiles")]
    public sealed class StaffProfilesController : ControllerBase
    {
        private readonly IStaffProfileQueries _queries;
        private readonly ITenantContext _tenantContext;

        public StaffProfilesController(IStaffProfileQueries queries, ITenantContext tenantContext)
        {
            _queries = queries;
            _tenantContext = tenantContext;
        }

        [HttpGet("me")]
        [ProducesResponseType(typeof(StaffProfileResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<StaffProfileResponse>> GetCurrentProfile(CancellationToken cancellationToken)
        {
            var userId = GetAuthenticatedUserId();

            var profile = await _queries.GetByUserIdAsync(
                _tenantContext.TenantId,
                userId,
                cancellationToken);

            if (profile is null)
            {
                return NotFound(new
                {
                    message = "No se encontró un perfil académico vinculado con la cuenta autenticada."
                });
            }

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
}
