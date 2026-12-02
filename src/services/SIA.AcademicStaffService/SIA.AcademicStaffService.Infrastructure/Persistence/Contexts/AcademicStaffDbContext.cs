using Microsoft.EntityFrameworkCore;
using SIA.AcademicStaffService.Domain.Entities;
using SIA.BuildingBlocks.Application.Tenancy;
using SIA.BuildingBlocks.Infrastructure.Tenancy;
using SIA.BuildingBlocks.Messaging.Outbox;

namespace SIA.AcademicStaffService.Infrastructure.Persistence.Contexts;

public sealed class AcademicStaffDbContext : DbContext, ITenantFilteredDbContext
{
    private readonly ICurrentTenant _currentTenant;

    public AcademicStaffDbContext(
        DbContextOptions<AcademicStaffDbContext> options,
        ICurrentTenant currentTenant)
        : base(options)
    {
        _currentTenant = currentTenant;
    }

    /// <summary>
    /// Tenant que aplican el filtro global y la guarda de escritura (ADR-03).
    /// </summary>
    public Guid? CurrentTenantId => _currentTenant.TenantId;

    public DbSet<Teacher> Teachers => Set<Teacher>();

    public DbSet<DivisionHead> DivisionHeads => Set<DivisionHead>();

    public DbSet<Coordinator> Coordinators => Set<Coordinator>();

    public DbSet<Person> Persons => Set<Person>();

    public DbSet<TeacherCompetency> TeacherCompetencies => Set<TeacherCompetency>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AcademicStaffDbContext).Assembly);
        modelBuilder.ApplyTenantQueryFilters(this);
    }
}
