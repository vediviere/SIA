using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SIA.AcademicStaffService.Contracts.IntegrationEvents;
using SIA.NotificationsService.Application.Models.Notifications;
using SIA.NotificationsService.Domain.References;
using SIA.NotificationsService.Infrastructure.Persistence;
using SIA.NotificationsService.Infrastructure.Persistence.DataStores;
using SIA.NotificationsService.Infrastructure.Persistence.Entities;
using SIA.SchedulingService.Contracts.IntegrationEvents;

namespace SIA.NotificationsService.Tests.Infrastructure.Persistence.DataStores;

public sealed class FailedSaveChangeTrackerTests
{
    private static readonly DateTime OccurredAtUtc = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("DivisionHead", EntityState.Added)]
    [InlineData("DivisionHead", EntityState.Modified)]
    [InlineData("PersonAccount", EntityState.Added)]
    [InlineData("PersonAccount", EntityState.Modified)]
    [InlineData("Notification", EntityState.Added)]
    [InlineData("Notification", EntityState.Modified)]
    public async Task FailedSave_ShouldPreservePreexistingPendingEntityAndDetachOperationChanges(
        string storeType,
        EntityState initialState)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var dbContext = new NotificationsDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var tenantId = Guid.NewGuid();
        var unchanged = CreateNotificationRecord(tenantId);
        dbContext.NotificationRecords.Add(unchanged);
        await dbContext.SaveChangesAsync();

        await dbContext.Database.ExecuteSqlRawAsync(
            """
            CREATE TRIGGER FailInboxInsert
            BEFORE INSERT ON InboxMessages
            BEGIN
                SELECT RAISE(ABORT, 'Inbox insert rejected for tracker cleanup test');
            END;
            """);

        var baseline = CreateNotificationRecord(tenantId);
        if (initialState == EntityState.Added)
        {
            dbContext.NotificationRecords.Add(baseline);
        }
        else
        {
            dbContext.NotificationRecords.Add(baseline);
            await dbContext.SaveChangesAsync();
            dbContext.Entry(baseline).State = EntityState.Modified;
        }

        var eventId = Guid.NewGuid();
        var notificationStore = new NotificationStore(dbContext);
        Func<Task<bool>> operation = storeType switch
        {
            "DivisionHead" => () => new DivisionHeadReferenceStore(dbContext, notificationStore)
                .SaveAsync(CreateDivisionHeadEvent(eventId, tenantId), CancellationToken.None),
            "PersonAccount" => () => new PersonAccountReferenceStore(dbContext, notificationStore)
                .SaveAsync(CreatePersonAccountEvent(eventId, tenantId), CancellationToken.None),
            "Notification" => () => notificationStore.SaveAsync(
                CreateNotificationEvent(eventId, tenantId), CancellationToken.None),
            _ => throw new ArgumentOutOfRangeException(nameof(storeType))
        };

        await Assert.ThrowsAsync<DbUpdateException>(async () => await operation());

        Assert.Equal(initialState, dbContext.Entry(baseline).State);
        Assert.Equal(EntityState.Unchanged, dbContext.Entry(unchanged).State);
        Assert.Same(baseline, Assert.Single(
            dbContext.ChangeTracker.Entries(),
            entry => ReferenceEquals(entry.Entity, baseline)).Entity);
        Assert.DoesNotContain(dbContext.ChangeTracker.Entries(), entry =>
            (entry.State is EntityState.Added or EntityState.Modified)
            && !ReferenceEquals(entry.Entity, baseline));
        Assert.DoesNotContain(dbContext.ChangeTracker.Entries<InboxMessage>(), entry => entry.Entity.Id == eventId);
        Assert.DoesNotContain(dbContext.ChangeTracker.Entries<DivisionHeadReference>(), entry =>
            storeType == "DivisionHead" && entry.Entity.DivisionHeadId == eventId);
        Assert.DoesNotContain(dbContext.ChangeTracker.Entries<PersonAccountReference>(), entry =>
            storeType == "PersonAccount" && entry.Entity.PersonId == eventId);
        Assert.DoesNotContain(dbContext.ChangeTracker.Entries<NotificationRecord>(), entry =>
            storeType == "Notification" && entry.Entity.SourceEventId == eventId);
    }

    [Theory]
    [InlineData("DivisionHead")]
    [InlineData("PersonAccount")]
    public async Task FailedSave_ShouldDetachPreviouslyUnchangedProjectionModifiedByOperation(string storeType)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var failureInterceptor = new ProjectionModificationFailureInterceptor();
        var options = new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseSqlite(connection)
            .AddInterceptors(failureInterceptor)
            .Options;
        await using var dbContext = new NotificationsDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var tenantId = Guid.NewGuid();
        var entityEventId = Guid.NewGuid();
        object projection;
        Func<Task<bool>> operation;
        var notificationStore = new NotificationStore(dbContext);

        if (storeType == "DivisionHead")
        {
            var divisionHeadId = Guid.NewGuid();
            var reference = new DivisionHeadReference(tenantId, divisionHeadId, Guid.NewGuid(), OccurredAtUtc);
            dbContext.DivisionHeadReferences.Add(reference);
            await dbContext.SaveChangesAsync();
            projection = reference;
            operation = () => new DivisionHeadReferenceStore(dbContext, notificationStore)
                .SaveAsync(new DivisionHeadReferenceEventData(
                    entityEventId,
                    AcademicStaffIntegrationEventTypes.DivisionHeadCreatedV1,
                    "SIA.AcademicStaffService",
                    tenantId,
                    Guid.NewGuid(),
                    divisionHeadId,
                    Guid.NewGuid(),
                    OccurredAtUtc.AddDays(1)), CancellationToken.None);
        }
        else
        {
            var personId = Guid.NewGuid();
            var reference = new PersonAccountReference(
                tenantId, personId, Guid.NewGuid(), true, OccurredAtUtc);
            dbContext.PersonAccountReferences.Add(reference);
            await dbContext.SaveChangesAsync();
            projection = reference;
            operation = () => new PersonAccountReferenceStore(dbContext, notificationStore)
                .SaveAsync(new PersonAccountReferenceEventData(
                    entityEventId,
                    Guid.NewGuid(),
                    tenantId,
                    personId,
                    Guid.NewGuid(),
                    OccurredAtUtc.AddDays(1),
                    "PersonAccountLinkedIntegrationEvent.v1",
                    "SIA.AcademicStaffService",
                    true), CancellationToken.None);
        }

        Assert.Equal(EntityState.Unchanged, dbContext.Entry(projection).State);
        failureInterceptor.BeforeFailure = () => dbContext.Entry(projection).State = EntityState.Modified;
        await Assert.ThrowsAsync<DbUpdateException>(async () => await operation());

        Assert.Equal(EntityState.Detached, dbContext.Entry(projection).State);
        Assert.DoesNotContain(dbContext.ChangeTracker.Entries<InboxMessage>(), entry => entry.Entity.Id == entityEventId);
    }

    private static NotificationRecord CreateNotificationRecord(Guid tenantId) => new(
        Guid.NewGuid(),
        SchedulingIntegrationEventTypes.AcademicLoadApprovedV1,
        tenantId,
        Guid.NewGuid(),
        OccurredAtUtc,
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        1,
        "Baseline notification");

    private static NotificationEventData CreateNotificationEvent(Guid eventId, Guid tenantId) => new(
        eventId,
        SchedulingIntegrationEventTypes.AcademicLoadApprovedV1,
        "SIA.SchedulingService",
        tenantId,
        Guid.NewGuid(),
        OccurredAtUtc,
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        1,
        "Operation notification");

    private static DivisionHeadReferenceEventData CreateDivisionHeadEvent(Guid eventId, Guid tenantId) => new(
        eventId,
        AcademicStaffIntegrationEventTypes.DivisionHeadCreatedV1,
        "SIA.AcademicStaffService",
        tenantId,
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        OccurredAtUtc);

    private static PersonAccountReferenceEventData CreatePersonAccountEvent(Guid eventId, Guid tenantId) => new(
        eventId,
        Guid.NewGuid(),
        tenantId,
        Guid.NewGuid(),
        Guid.NewGuid(),
        OccurredAtUtc,
        "PersonAccountLinkedIntegrationEvent.v1",
        "SIA.AcademicStaffService",
        true);

    private sealed class ProjectionModificationFailureInterceptor : SaveChangesInterceptor
    {
        public Action? BeforeFailure { get; set; }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (BeforeFailure is not null)
            {
                BeforeFailure();
                throw new DbUpdateException("Injected failure after operation changes the projection.");
            }

            return ValueTask.FromResult(result);
        }
    }
}
