using Microsoft.AspNetCore.Http;
using SIA.BuildingBlocks.Application.Tenancy;

namespace SIA.BuildingBlocks.WebApi.Tenancy;

/// <summary>
/// Tenant actual: el fijado con <see cref="TenantScope"/> (consumidores y procesos en segundo plano) o,
/// si no hay, el claim <c>tenant_id</c> del token. Sin ninguno de los dos, <c>null</c>.
/// </summary>
public sealed class HttpCurrentTenant : ICurrentTenant
{
    public const string TenantClaimType = "tenant_id";

    private readonly TenantScope _tenantScope;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpCurrentTenant(TenantScope tenantScope, IHttpContextAccessor httpContextAccessor)
    {
        _tenantScope = tenantScope;
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? TenantId
    {
        get
        {
            if (_tenantScope.Current is { } scopedTenantId)
            {
                return scopedTenantId;
            }

            var claimValue = _httpContextAccessor.HttpContext?.User.FindFirst(TenantClaimType)?.Value;

            return Guid.TryParse(claimValue, out var tenantId) && tenantId != Guid.Empty ? tenantId : null;
        }
    }
}
