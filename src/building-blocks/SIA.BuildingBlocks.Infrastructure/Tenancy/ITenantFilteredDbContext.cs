namespace SIA.BuildingBlocks.Infrastructure.Tenancy;

/// <summary>
/// DbContext que aplica el filtro global de tenant. EF evalúa <see cref="CurrentTenantId"/> en cada consulta,
/// por eso el filtro debe leer esta propiedad y no un valor fijo.
/// </summary>
public interface ITenantFilteredDbContext
{
    Guid? CurrentTenantId { get; }
}
