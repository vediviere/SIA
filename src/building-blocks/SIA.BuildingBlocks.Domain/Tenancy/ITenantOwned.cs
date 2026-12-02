namespace SIA.BuildingBlocks.Domain.Tenancy;

/// <summary>
/// Marca las entidades cuyos datos pertenecen a un tenant. La persistencia aplica sobre ellas el filtro
/// global de tenant y la guarda de escritura (ADR-03).
/// </summary>
public interface ITenantOwned
{
    Guid TenantId { get; }
}
