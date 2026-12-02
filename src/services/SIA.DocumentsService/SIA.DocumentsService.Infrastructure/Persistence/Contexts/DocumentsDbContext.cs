using Microsoft.EntityFrameworkCore;
using SIA.BuildingBlocks.Application.Tenancy;
using SIA.BuildingBlocks.Infrastructure.Tenancy;
using SIA.BuildingBlocks.Messaging.Inbox;
using SIA.DocumentsService.Domain.Entities;

namespace SIA.DocumentsService.Infrastructure.Persistence.Contexts;

public sealed class DocumentsDbContext : DbContext, ITenantFilteredDbContext
{
    private readonly ICurrentTenant _currentTenant;

    public DocumentsDbContext(DbContextOptions<DocumentsDbContext> options, ICurrentTenant currentTenant)
        : base(options)
    {
        _currentTenant = currentTenant;
    }

    /// <summary>
    /// Tenant que aplican el filtro global y la guarda de escritura (ADR-03).
    /// </summary>
    public Guid? CurrentTenantId => _currentTenant.TenantId;

    public DbSet<Document> Documents => Set<Document>();

    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DocumentsDbContext).Assembly);
        modelBuilder.ApplyTenantQueryFilters(this);
    }
}
