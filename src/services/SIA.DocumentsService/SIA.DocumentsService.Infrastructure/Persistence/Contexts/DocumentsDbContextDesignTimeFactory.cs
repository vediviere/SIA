using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SIA.BuildingBlocks.Application.Tenancy;

namespace SIA.DocumentsService.Infrastructure.Persistence.Contexts;

/// <summary>
/// Solo para las herramientas de EF (migraciones). Permite generar migraciones sin arrancar la Api ni
/// necesitar secretos. No se usa en tiempo de ejecución.
/// </summary>
public sealed class DocumentsDbContextDesignTimeFactory : IDesignTimeDbContextFactory<DocumentsDbContext>
{
    private const string LocalConnectionString =
        "Server=localhost;Database=SIA_DocumentsDb;Trusted_Connection=True;TrustServerCertificate=True;";

    public DocumentsDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<DocumentsDbContext>()
            .UseSqlServer(LocalConnectionString)
            .Options;

        return new DocumentsDbContext(options, new NoCurrentTenant());
    }

    private sealed class NoCurrentTenant : ICurrentTenant
    {
        public Guid? TenantId => null;
    }
}
