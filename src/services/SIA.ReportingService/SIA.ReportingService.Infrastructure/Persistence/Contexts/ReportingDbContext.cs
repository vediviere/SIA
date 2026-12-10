using Microsoft.EntityFrameworkCore;
using SIA.BuildingBlocks.Messaging.Inbox;
using SIA.ReportingService.Domain.Entities;

namespace SIA.ReportingService.Infrastructure.Persistence.Contexts;

public sealed class ReportingDbContext : DbContext
{
    public ReportingDbContext(DbContextOptions<ReportingDbContext> options) : base(options)
    {
    }
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<ApprovedAcademicLoad> ApprovedAcademicLoads => Set<ApprovedAcademicLoad>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ReportingDbContext).Assembly);
    }
}
