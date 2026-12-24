using Microsoft.EntityFrameworkCore;
using SIA.NotificationsService.Domain.References;
using SIA.NotificationsService.Infrastructure.Persistence.Entities;

namespace SIA.NotificationsService.Infrastructure.Persistence;

public sealed class NotificationsDbContext : DbContext
{
    public NotificationsDbContext(DbContextOptions<NotificationsDbContext> options) : base(options)
    {
    }

    public DbSet<NotificationRecord> NotificationRecords => Set<NotificationRecord>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<DivisionHeadReference> DivisionHeadReferences => Set<DivisionHeadReference>();
    public DbSet<PersonAccountReference> PersonAccountReferences => Set<PersonAccountReference>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(NotificationsDbContext).Assembly);
    }
}
