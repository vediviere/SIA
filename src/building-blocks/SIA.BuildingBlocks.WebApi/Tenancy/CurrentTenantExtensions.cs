using Microsoft.Extensions.DependencyInjection;
using SIA.BuildingBlocks.Application.Tenancy;

namespace SIA.BuildingBlocks.WebApi.Tenancy;

public static class CurrentTenantExtensions
{
    /// <summary>
    /// Registra <see cref="TenantScope"/> y <see cref="ICurrentTenant"/> basado en el token (ADR-03).
    /// </summary>
    public static IServiceCollection AddSiaCurrentTenant(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddSingleton<TenantScope>();
        services.AddScoped<ICurrentTenant, HttpCurrentTenant>();

        return services;
    }
}
