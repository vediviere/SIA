using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SIA.BuildingBlocks.Domain.Tenancy;

namespace SIA.BuildingBlocks.Infrastructure.Tenancy;

/// <summary>
/// Rechaza guardar entidades <see cref="ITenantOwned"/> agregadas o modificadas cuyo <c>TenantId</c> no sea
/// el tenant actual del DbContext, o cuando no hay tenant. No guarda nada si alguna entidad no cumple.
/// </summary>
public sealed class TenantWriteGuardInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        EnsureTenant(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void EnsureTenant(DbContext? context)
    {
        if (context is not ITenantFilteredDbContext tenantContext)
        {
            return;
        }

        var currentTenantId = tenantContext.CurrentTenantId;

        foreach (var entry in context.ChangeTracker.Entries<ITenantOwned>())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified))
            {
                continue;
            }

            if (currentTenantId is null || entry.Entity.TenantId != currentTenantId)
            {
                throw new InvalidOperationException(
                    $"Se intentó guardar {entry.Metadata.ClrType.Name} fuera del tenant actual. La operación se canceló.");
            }
        }
    }
}
