namespace SIA.BuildingBlocks.Application.Tenancy;

/// <summary>
/// Tenant de la operación en curso. <c>null</c> cuando no hay tenant: el filtro global no devuelve filas
/// y la guarda rechaza escrituras de entidades del tenant (ADR-03, falla cerrado).
/// </summary>
public interface ICurrentTenant
{
    Guid? TenantId { get; }
}
