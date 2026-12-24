using MassTransit;
using MassTransit.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIA.AcademicStaffService.Contracts.IntegrationEvents.DivisionHeads;
using SIA.NotificationsService.Application.Interfaces.DataStores;
using SIA.NotificationsService.Application.Models.Notifications;
using SIA.NotificationsService.Domain.References;
using SIA.NotificationsService.Infrastructure.MessageBus.Consumers;
using SIA.NotificationsService.Infrastructure.Persistence;
using SIA.NotificationsService.Infrastructure.Persistence.DataStores;
using SIA.NotificationsService.Infrastructure.Persistence.Entities;
using SIA.SchedulingService.Contracts.IntegrationEvents;

namespace SIA.NotificationsService.Tests.Infrastructure.Consumers;

public sealed class DivisionHeadCreatedConsumerTests
{
    private static readonly DateTime Earlier = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = new(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Consume_WithCreatedEvent_ShouldPersistReferenceAndInboxUsingContractEventId()
    {
        await using var connection = await OpenConnectionAsync();
        var services = CreateServices(connection);
        await using var provider = services.BuildServiceProvider(true);
        await EnsureCreatedAsync(provider);

        var harness = await provider.StartTestHarness();
        var message = CreateEvent();
        var transportMessageId = Guid.NewGuid();
        await harness.Bus.Publish(message, context => context.MessageId = transportMessageId);

        Assert.True(await harness.GetConsumerHarness<DivisionHeadCreatedConsumer>()
            .Consumed.Any<DivisionHeadCreatedIntegrationEvent>());

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var reference = Assert.Single(await db.DivisionHeadReferences.AsNoTracking().ToListAsync());
        var inbox = Assert.Single(await db.InboxMessages.AsNoTracking().ToListAsync());
        Assert.Equal(message.TenantId, reference.TenantId);
        Assert.Equal(message.DivisionHeadId, reference.DivisionHeadId);
        Assert.Equal(message.PersonId, reference.PersonId);
        Assert.Equal(message.OccurredAtUtc, reference.SourceOccurredAtUtc);
        Assert.Equal(message.EventId, inbox.Id);
        Assert.NotEqual(transportMessageId, inbox.Id);
        Assert.Equal(message.TenantId, inbox.TenantId);
        Assert.Equal(message.CorrelationId, inbox.CorrelationId);
        Assert.NotNull(inbox.ProcessedAtUtc);
    }

    [Fact]
    public async Task Store_WithSameEventIdAndDifferentTransportDeliveries_ShouldPersistOnce()
    {
        await using var connection = await OpenConnectionAsync();
        await using var db = new NotificationsDbContext(CreateOptions(connection));
        await db.Database.EnsureCreatedAsync();
        var store = new DivisionHeadReferenceStore(db, new NotificationStore(db));
        var eventData = CreateData();

        Assert.True(await store.SaveAsync(eventData, CancellationToken.None));
        var newerEvent = eventData with { EventId = Guid.NewGuid(), OccurredAtUtc = Later };
        Assert.True(await store.SaveAsync(newerEvent, CancellationToken.None));
        Assert.False(await store.SaveAsync(eventData, CancellationToken.None));

        var reference = Assert.Single(await db.DivisionHeadReferences.AsNoTracking().ToListAsync());
        Assert.Equal(eventData.PersonId, reference.PersonId);
        Assert.Equal(Later, reference.SourceOccurredAtUtc);
        Assert.Equal(2, await db.InboxMessages.CountAsync());
    }

    [Fact]
    public async Task Store_WithDuplicateEventIdAndDifferentPerson_ShouldKeepProjectionAndResolveUsingPersistedPerson()
    {
        await using var connection = await OpenConnectionAsync();
        await using var db = new NotificationsDbContext(CreateOptions(connection));
        await db.Database.EnsureCreatedAsync();
        var tenantId = Guid.NewGuid();
        var divisionHeadId = Guid.NewGuid();
        var currentPersonId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var notificationStore = new NotificationStore(db);
        var approval = CreateApprovalData(tenantId, divisionHeadId);
        await notificationStore.SaveAsync(approval, CancellationToken.None);

        var originalReferenceEvent = CreateData() with
        {
            TenantId = tenantId,
            DivisionHeadId = divisionHeadId,
            PersonId = currentPersonId,
            OccurredAtUtc = Earlier
        };
        db.DivisionHeadReferences.Add(new DivisionHeadReference(
            tenantId, divisionHeadId, currentPersonId, Earlier));
        db.PersonAccountReferences.Add(new PersonAccountReference(
            tenantId, currentPersonId, currentUserId, true, Later));
        var inbox = new InboxMessage(
            originalReferenceEvent.EventId,
            originalReferenceEvent.EventType,
            originalReferenceEvent.SourceService,
            originalReferenceEvent.TenantId,
            originalReferenceEvent.CorrelationId);
        inbox.MarkAsProcessed();
        db.InboxMessages.Add(inbox);
        await db.SaveChangesAsync();

        var duplicateWithDifferentPayload = originalReferenceEvent with
        {
            PersonId = Guid.NewGuid(),
            OccurredAtUtc = Later
        };
        Assert.False(await new DivisionHeadReferenceStore(db, notificationStore)
            .SaveAsync(duplicateWithDifferentPayload, CancellationToken.None));

        var reference = Assert.Single(await db.DivisionHeadReferences.AsNoTracking().ToListAsync());
        var notification = Assert.Single(await db.NotificationRecords.AsNoTracking().ToListAsync());
        Assert.Equal(currentPersonId, reference.PersonId);
        Assert.Equal(Earlier, reference.SourceOccurredAtUtc);
        Assert.Equal(currentUserId, notification.RecipientUserId);
        Assert.NotNull(notification.GeneratedAtUtc);
        Assert.Equal(2, await db.InboxMessages.CountAsync());
    }

    [Fact]
    public async Task Store_WithNewerEventForSamePerson_ShouldAdvanceSourceOccurredAtUtc()
    {
        await using var connection = await OpenConnectionAsync();
        await using var db = new NotificationsDbContext(CreateOptions(connection));
        await db.Database.EnsureCreatedAsync();
        var original = CreateData();
        db.DivisionHeadReferences.Add(new DivisionHeadReference(
            original.TenantId,
            original.DivisionHeadId,
            original.PersonId,
            Earlier));
        await db.SaveChangesAsync();

        var newer = original with { EventId = Guid.NewGuid(), OccurredAtUtc = Later };
        Assert.True(await new DivisionHeadReferenceStore(db, new NotificationStore(db))
            .SaveAsync(newer, CancellationToken.None));

        var reference = Assert.Single(await db.DivisionHeadReferences.AsNoTracking().ToListAsync());
        Assert.Equal(original.PersonId, reference.PersonId);
        Assert.Equal(Later, reference.SourceOccurredAtUtc);
        Assert.Single(await db.InboxMessages.ToListAsync());
    }

    [Fact]
    public async Task Store_WithOlderEvent_ShouldKeepNewerReferenceButRecordEvent()
    {
        await using var connection = await OpenConnectionAsync();
        await using var db = new NotificationsDbContext(CreateOptions(connection));
        await db.Database.EnsureCreatedAsync();
        var tenantId = Guid.NewGuid();
        var divisionHeadId = Guid.NewGuid();
        var latestPersonId = Guid.NewGuid();
        db.DivisionHeadReferences.Add(new(tenantId, divisionHeadId, latestPersonId, Later));
        await db.SaveChangesAsync();
        var oldEvent = CreateData() with
        {
            TenantId = tenantId,
            DivisionHeadId = divisionHeadId,
            PersonId = Guid.NewGuid(),
            OccurredAtUtc = Earlier
        };

        Assert.True(await new DivisionHeadReferenceStore(db, new NotificationStore(db))
            .SaveAsync(oldEvent, CancellationToken.None));
        var reference = Assert.Single(await db.DivisionHeadReferences.AsNoTracking().ToListAsync());
        Assert.Equal(latestPersonId, reference.PersonId);
        Assert.Equal(Later, reference.SourceOccurredAtUtc);
        Assert.Single(await db.InboxMessages.ToListAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Store_WithDifferentPersonId_ShouldKeepReferenceAndRecordEvent(bool useLaterTimestamp)
    {
        await using var connection = await OpenConnectionAsync();
        await using var db = new NotificationsDbContext(CreateOptions(connection));
        await db.Database.EnsureCreatedAsync();
        var tenantId = Guid.NewGuid();
        var divisionHeadId = Guid.NewGuid();
        var originalPersonId = Guid.NewGuid();
        db.DivisionHeadReferences.Add(new(tenantId, divisionHeadId, originalPersonId, Earlier));
        await db.SaveChangesAsync();
        var conflictingEvent = CreateData() with
        {
            TenantId = tenantId,
            DivisionHeadId = divisionHeadId,
            PersonId = Guid.NewGuid(),
            OccurredAtUtc = useLaterTimestamp ? Later : Earlier
        };

        Assert.True(await new DivisionHeadReferenceStore(db, new NotificationStore(db))
            .SaveAsync(conflictingEvent, CancellationToken.None));

        var reference = Assert.Single(await db.DivisionHeadReferences.AsNoTracking().ToListAsync());
        var inbox = Assert.Single(await db.InboxMessages.AsNoTracking().ToListAsync());
        Assert.Equal(originalPersonId, reference.PersonId);
        Assert.Equal(Earlier, reference.SourceOccurredAtUtc);
        Assert.Equal(conflictingEvent.EventId, inbox.Id);
        Assert.Equal(conflictingEvent.TenantId, inbox.TenantId);
        Assert.NotNull(inbox.ProcessedAtUtc);
    }

    [Fact]
    public async Task Store_WithSameDivisionHeadIdInDifferentTenants_ShouldKeepBothReferences()
    {
        await using var connection = await OpenConnectionAsync();
        await using var db = new NotificationsDbContext(CreateOptions(connection));
        await db.Database.EnsureCreatedAsync();
        var divisionHeadId = Guid.NewGuid();
        var store = new DivisionHeadReferenceStore(db, new NotificationStore(db));

        Assert.True(await store.SaveAsync(CreateData() with { DivisionHeadId = divisionHeadId }, CancellationToken.None));
        Assert.True(await store.SaveAsync(CreateData() with { DivisionHeadId = divisionHeadId }, CancellationToken.None));

        Assert.Equal(2, await db.DivisionHeadReferences.CountAsync());
    }

    [Fact]
    public async Task Store_WhenInboxInsertFails_ShouldRollbackReferenceAndPropagateError()
    {
        await using var connection = await OpenConnectionAsync();
        await using var db = new NotificationsDbContext(CreateOptions(connection));
        await db.Database.EnsureCreatedAsync();
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER FailInboxInsert BEFORE INSERT ON InboxMessages
            BEGIN SELECT RAISE(ABORT, 'Inbox insert rejected'); END;
            """);

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            new DivisionHeadReferenceStore(db, new NotificationStore(db))
                .SaveAsync(CreateData(), CancellationToken.None));

        Assert.Empty(await db.DivisionHeadReferences.AsNoTracking().ToListAsync());
        Assert.Empty(await db.InboxMessages.AsNoTracking().ToListAsync());
    }

    private static ServiceCollection CreateServices(SqliteConnection connection)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<NotificationsDbContext>(options => options.UseSqlite(connection));
        services.AddScoped<INotificationStore, NotificationStore>();
        services.AddScoped<IDivisionHeadReferenceStore, DivisionHeadReferenceStore>();
        services.AddMassTransitTestHarness(configurator => configurator.AddConsumer<DivisionHeadCreatedConsumer>());
        return services;
    }

    private static async Task EnsureCreatedAsync(ServiceProvider provider)
    {
        using var scope = provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<NotificationsDbContext>().Database.EnsureCreatedAsync();
    }

    private static async Task<SqliteConnection> OpenConnectionAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        return connection;
    }

    private static DbContextOptions<NotificationsDbContext> CreateOptions(SqliteConnection connection) =>
        new DbContextOptionsBuilder<NotificationsDbContext>().UseSqlite(connection).Options;

    private static DivisionHeadCreatedIntegrationEvent CreateEvent() => new()
    {
        EventId = Guid.NewGuid(),
        CorrelationId = Guid.NewGuid(),
        OccurredAtUtc = Earlier,
        TenantId = Guid.NewGuid(),
        DivisionHeadId = Guid.NewGuid(),
        ProgramId = Guid.NewGuid(),
        PersonId = Guid.NewGuid(),
        Status = true
    };

    private static DivisionHeadReferenceEventData CreateData() => new(
        Guid.NewGuid(),
        "DivisionHeadCreatedIntegrationEvent.v1",
        "SIA.AcademicStaffService",
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        Earlier);

    private static NotificationEventData CreateApprovalData(Guid tenantId, Guid divisionHeadId) => new(
        Guid.NewGuid(),
        SchedulingIntegrationEventTypes.AcademicLoadApprovedV1,
        "SIA.SchedulingService",
        tenantId,
        Guid.NewGuid(),
        Earlier,
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        divisionHeadId,
        1,
        "Aprobada");
}
