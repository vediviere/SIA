using SIA.BuildingBlocks.Application.Tenancy;

namespace SIA.DocumentsService.Tests.Common.Fakes;

/// <summary>
/// Tenant actual tomado solo de <see cref="TenantScope"/>, como ocurre en un consumidor de eventos sin solicitud HTTP.
/// </summary>
public sealed class ScopedCurrentTenant : ICurrentTenant
{
    private readonly TenantScope _tenantScope;

    public ScopedCurrentTenant(TenantScope tenantScope)
    {
        _tenantScope = tenantScope;
    }

    public Guid? TenantId => _tenantScope.Current;
}
