using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SIA.BuildingBlocks.Domain.Tenancy;

namespace SIA.BuildingBlocks.Infrastructure.Tenancy;

public static class TenantQueryFilterExtensions
{
    /// <summary>
    /// Nombre del filtro. Para ignorarlo en un caso documentado: <c>IgnoreQueryFilters([TenantQueryFilterExtensions.FilterName])</c>.
    /// </summary>
    public const string FilterName = "Tenant";

    /// <summary>
    /// Aplica a cada entidad <see cref="ITenantOwned"/> del modelo el filtro
    /// <c>CurrentTenantId != null &amp;&amp; TenantId == CurrentTenantId</c>. Sin tenant no devuelve filas.
    /// Llamar al final de <c>OnModelCreating</c>.
    /// </summary>
    public static ModelBuilder ApplyTenantQueryFilters(this ModelBuilder modelBuilder, ITenantFilteredDbContext dbContext)
    {
        var tenantOwnedTypes = modelBuilder.Model.GetEntityTypes()
            .Where(entityType => entityType.BaseType is null && typeof(ITenantOwned).IsAssignableFrom(entityType.ClrType))
            .Select(entityType => entityType.ClrType)
            .ToList();

        foreach (var clrType in tenantOwnedTypes)
        {
            modelBuilder.Entity(clrType).HasQueryFilter(FilterName, BuildFilter(clrType, dbContext));
        }

        return modelBuilder;
    }

    private static LambdaExpression BuildFilter(Type entityType, ITenantFilteredDbContext dbContext)
    {
        var entity = Expression.Parameter(entityType, "entity");
        var currentTenantId = Expression.Property(Expression.Constant(dbContext), nameof(ITenantFilteredDbContext.CurrentTenantId));
        var entityTenantId = Expression.Convert(Expression.Property(entity, nameof(ITenantOwned.TenantId)), typeof(Guid?));

        var body = Expression.AndAlso(
            Expression.NotEqual(currentTenantId, Expression.Constant(null, typeof(Guid?))),
            Expression.Equal(entityTenantId, currentTenantId));

        return Expression.Lambda(body, entity);
    }
}
