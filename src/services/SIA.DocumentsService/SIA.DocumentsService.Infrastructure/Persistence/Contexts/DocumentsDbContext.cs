using Microsoft.EntityFrameworkCore;
using SIA.BuildingBlocks.Application.Tenancy;
using SIA.BuildingBlocks.Infrastructure.Tenancy;
using SIA.BuildingBlocks.Messaging.Inbox;
using SIA.DocumentsService.Domain.Entities;
using SIA.DocumentsService.Domain.References;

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

    public DbSet<Letterhead> Letterheads => Set<Letterhead>();

    // Copias locales de datos de referencia alimentadas por eventos (ADR-04, sección 6).
    public DbSet<PersonReference> PersonReferences => Set<PersonReference>();

    public DbSet<PersonAccountReference> PersonAccountReferences => Set<PersonAccountReference>();

    public DbSet<TeacherReference> TeacherReferences => Set<TeacherReference>();

    public DbSet<DivisionHeadReference> DivisionHeadReferences => Set<DivisionHeadReference>();

    public DbSet<AcademicPeriodReference> AcademicPeriodReferences => Set<AcademicPeriodReference>();

    public DbSet<EducationalProgramReference> EducationalProgramReferences => Set<EducationalProgramReference>();

    public DbSet<SubjectReference> SubjectReferences => Set<SubjectReference>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DocumentsDbContext).Assembly);
        modelBuilder.ApplyTenantQueryFilters(this);
    }
}
