using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SIA.NotificationsService.Application.Models.Notifications;
using SIA.NotificationsService.Domain.References;
using SIA.NotificationsService.Infrastructure.Persistence;
using SIA.NotificationsService.Infrastructure.Persistence.DataStores;
using SIA.NotificationsService.Infrastructure.Persistence.Entities;
using SIA.SchedulingService.Contracts.IntegrationEvents;

namespace SIA.NotificationsService.Tests.Infrastructure.Persistence.DataStores;

public sealed class PersonAccountReferenceStoreTests
{
    private static readonly DateTime Earlier = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = new(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task SaveAsync_WithNewEvent_ShouldPersistOneReferenceAndProcessedInbox()
    {
        await using var connection = await OpenConnectionAsync();
        await using var dbContext = new NotificationsDbContext(CreateOptions(connection));
        await dbContext.Database.EnsureCreatedAsync();
        var eventData = CreateData();

        var result = await new PersonAccountReferenceStore(dbContext, new NotificationStore(dbContext))
            .SaveAsync(eventData, CancellationToken.None);

        var reference = Assert.Single(await dbContext.PersonAccountReferences.AsNoTracking().ToListAsync());
        var inbox = Assert.Single(await dbContext.InboxMessages.AsNoTracking().ToListAsync());
        Assert.True(result);
        Assert.Equal(eventData.TenantId, reference.TenantId);
        Assert.Equal(eventData.PersonId, reference.PersonId);
        Assert.Equal(eventData.UserId, reference.UserId);
        Assert.Equal(eventData.IsActive, reference.IsActive);
        Assert.Equal(eventData.OccurredAtUtc, reference.SourceOccurredAtUtc);
        Assert.Equal(eventData.EventId, inbox.Id);
        Assert.Equal(eventData.EventType, inbox.EventType);
        Assert.Equal(eventData.SourceService, inbox.SourceService);
        Assert.Equal(eventData.TenantId, inbox.TenantId);
        Assert.Equal(eventData.CorrelationId, inbox.CorrelationId);
        Assert.NotNull(inbox.ProcessedAtUtc);
    }

    [Fact]
    public async Task SaveAsync_WithExistingReference_ShouldUpdateAccountLink()
    {
        await using var connection = await OpenConnectionAsync();
        await using var dbContext = new NotificationsDbContext(CreateOptions(connection));
        await dbContext.Database.EnsureCreatedAsync();
        var tenantId = Guid.NewGuid();
        var personId = Guid.NewGuid();
        var newUserId = Guid.NewGuid();
        dbContext.PersonAccountReferences.Add(
            new PersonAccountReference(tenantId, personId, Guid.NewGuid(), false, Earlier));
        await dbContext.SaveChangesAsync();
        var eventData = CreateData(tenantId: tenantId, personId: personId, userId: newUserId,
            occurredAtUtc: Later, isActive: true);

        await new PersonAccountReferenceStore(dbContext, new NotificationStore(dbContext))
            .SaveAsync(eventData, CancellationToken.None);

        var reference = Assert.Single(await dbContext.PersonAccountReferences.AsNoTracking().ToListAsync());
        Assert.Equal(newUserId, reference.UserId);
        Assert.True(reference.IsActive);
        Assert.Equal(Later, reference.SourceOccurredAtUtc);
        Assert.Single(await dbContext.InboxMessages.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task SaveAsync_WithUnlinkEvent_ShouldDeactivateAndKeepUserId()
    {
        await using var connection = await OpenConnectionAsync();
        await using var dbContext = new NotificationsDbContext(CreateOptions(connection));
        await dbContext.Database.EnsureCreatedAsync();
        var tenantId = Guid.NewGuid();
        var personId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        dbContext.PersonAccountReferences.Add(
            new PersonAccountReference(tenantId, personId, userId, true, Earlier));
        await dbContext.SaveChangesAsync();
        var eventData = CreateData(tenantId: tenantId, personId: personId, userId: userId,
            occurredAtUtc: Later, isActive: false,
            eventType: "PersonAccountUnlinkedIntegrationEvent.v1");

        await new PersonAccountReferenceStore(dbContext, new NotificationStore(dbContext))
            .SaveAsync(eventData, CancellationToken.None);

        var reference = Assert.Single(await dbContext.PersonAccountReferences.AsNoTracking().ToListAsync());
        Assert.Equal(userId, reference.UserId);
        Assert.False(reference.IsActive);
        Assert.Equal(Later, reference.SourceOccurredAtUtc);
    }

    [Fact]
    public async Task SaveAsync_WithRelinkEvent_ShouldReactivateWithDifferentUserId()
    {
        await using var connection = await OpenConnectionAsync();
        await using var dbContext = new NotificationsDbContext(CreateOptions(connection));
        await dbContext.Database.EnsureCreatedAsync();
        var tenantId = Guid.NewGuid();
        var personId = Guid.NewGuid();
        var newUserId = Guid.NewGuid();
        dbContext.PersonAccountReferences.Add(
            new PersonAccountReference(tenantId, personId, Guid.NewGuid(), false, Earlier));
        await dbContext.SaveChangesAsync();
        var eventData = CreateData(tenantId: tenantId, personId: personId,
            userId: newUserId, occurredAtUtc: Later, isActive: true);

        await new PersonAccountReferenceStore(dbContext, new NotificationStore(dbContext))
            .SaveAsync(eventData, CancellationToken.None);

        var reference = Assert.Single(await dbContext.PersonAccountReferences.AsNoTracking().ToListAsync());
        Assert.Equal(newUserId, reference.UserId);
        Assert.True(reference.IsActive);
        Assert.Equal(Later, reference.SourceOccurredAtUtc);
    }

    [Fact]
    public async Task SaveAsync_WithDuplicateEventId_ShouldPersistOnlyOneReferenceAndInbox()
    {
        await using var connection = await OpenConnectionAsync();
        await using var dbContext = new NotificationsDbContext(CreateOptions(connection));
        await dbContext.Database.EnsureCreatedAsync();
        var store = new PersonAccountReferenceStore(dbContext, new NotificationStore(dbContext));
        var eventData = CreateData();

        Assert.True(await store.SaveAsync(eventData, CancellationToken.None));
        var currentUserId = Guid.NewGuid();
        var newerEvent = eventData with
        {
            EventId = Guid.NewGuid(),
            UserId = currentUserId,
            IsActive = false,
            OccurredAtUtc = Later
        };
        Assert.True(await store.SaveAsync(newerEvent, CancellationToken.None));
        Assert.False(await store.SaveAsync(eventData, CancellationToken.None));

        var reference = Assert.Single(await dbContext.PersonAccountReferences.AsNoTracking().ToListAsync());
        Assert.Equal(currentUserId, reference.UserId);
        Assert.False(reference.IsActive);
        Assert.Equal(Later, reference.SourceOccurredAtUtc);
        Assert.Equal(2, await dbContext.InboxMessages.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task SaveAsync_WithDuplicateEventIdAndDifferentPayload_ShouldKeepProjectionAndResolveUsingPersistedState()
    {
        await using var connection = await OpenConnectionAsync();
        await using var dbContext = new NotificationsDbContext(CreateOptions(connection));
        await dbContext.Database.EnsureCreatedAsync();
        var tenantId = Guid.NewGuid();
        var personId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var notificationStore = new NotificationStore(dbContext);
        var approval = CreateApprovalData(tenantId);
        await notificationStore.SaveAsync(approval, CancellationToken.None);

        dbContext.DivisionHeadReferences.Add(new DivisionHeadReference(
            tenantId, approval.DivisionHeadId, personId, Earlier));
        dbContext.PersonAccountReferences.Add(new PersonAccountReference(
            tenantId, personId, currentUserId, true, Later));
        var originalAccountEvent = CreateData(
            tenantId: tenantId,
            personId: personId,
            userId: currentUserId,
            occurredAtUtc: Later,
            isActive: true);
        var inbox = new InboxMessage(
            originalAccountEvent.EventId,
            originalAccountEvent.EventType,
            originalAccountEvent.SourceService,
            originalAccountEvent.TenantId,
            originalAccountEvent.CorrelationId);
        inbox.MarkAsProcessed();
        dbContext.InboxMessages.Add(inbox);
        await dbContext.SaveChangesAsync();

        var duplicateWithDifferentPayload = originalAccountEvent with
        {
            UserId = Guid.NewGuid(),
            IsActive = false,
            OccurredAtUtc = Later.AddDays(1)
        };
        Assert.False(await new PersonAccountReferenceStore(dbContext, notificationStore)
            .SaveAsync(duplicateWithDifferentPayload, CancellationToken.None));

        var reference = Assert.Single(await dbContext.PersonAccountReferences.AsNoTracking().ToListAsync());
        var notification = Assert.Single(await dbContext.NotificationRecords.AsNoTracking().ToListAsync());
        Assert.Equal(currentUserId, reference.UserId);
        Assert.True(reference.IsActive);
        Assert.Equal(Later, reference.SourceOccurredAtUtc);
        Assert.Equal(currentUserId, notification.RecipientUserId);
        Assert.NotNull(notification.GeneratedAtUtc);
        Assert.Equal(2, await dbContext.InboxMessages.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task SaveAsync_WithSamePersonInDifferentTenants_ShouldKeepBothReferences()
    {
        await using var connection = await OpenConnectionAsync();
        await using var dbContext = new NotificationsDbContext(CreateOptions(connection));
        await dbContext.Database.EnsureCreatedAsync();
        var personId = Guid.NewGuid();
        var firstTenantId = Guid.NewGuid();
        var secondTenantId = Guid.NewGuid();
        var store = new PersonAccountReferenceStore(dbContext, new NotificationStore(dbContext));

        await store.SaveAsync(CreateData(tenantId: firstTenantId, personId: personId), CancellationToken.None);
        await store.SaveAsync(CreateData(tenantId: secondTenantId, personId: personId), CancellationToken.None);

        var references = await dbContext.PersonAccountReferences.AsNoTracking().ToListAsync();
        Assert.Equal(2, references.Count);
        Assert.Contains(references, reference => reference.TenantId == firstTenantId);
        Assert.Contains(references, reference => reference.TenantId == secondTenantId);
        Assert.Equal(2, await dbContext.InboxMessages.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task SaveAsync_WithOlderEvent_ShouldKeepReferenceButRecordInbox()
    {
        await using var connection = await OpenConnectionAsync();
        await using var dbContext = new NotificationsDbContext(CreateOptions(connection));
        await dbContext.Database.EnsureCreatedAsync();
        var tenantId = Guid.NewGuid();
        var personId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        dbContext.PersonAccountReferences.Add(
            new PersonAccountReference(tenantId, personId, currentUserId, true, Later));
        await dbContext.SaveChangesAsync();
        var olderEvent = CreateData(tenantId: tenantId, personId: personId,
            occurredAtUtc: Earlier, isActive: false);

        await new PersonAccountReferenceStore(dbContext, new NotificationStore(dbContext))
            .SaveAsync(olderEvent, CancellationToken.None);

        var reference = Assert.Single(await dbContext.PersonAccountReferences.AsNoTracking().ToListAsync());
        var inbox = Assert.Single(await dbContext.InboxMessages.AsNoTracking().ToListAsync());
        Assert.Equal(currentUserId, reference.UserId);
        Assert.True(reference.IsActive);
        Assert.Equal(Later, reference.SourceOccurredAtUtc);
        Assert.Equal(olderEvent.EventId, inbox.Id);
        Assert.NotNull(inbox.ProcessedAtUtc);
    }

    [Fact]
    public async Task SaveAsync_WithEqualTimestamp_ShouldApplyEvent()
    {
        await using var connection = await OpenConnectionAsync();
        await using var dbContext = new NotificationsDbContext(CreateOptions(connection));
        await dbContext.Database.EnsureCreatedAsync();
        var tenantId = Guid.NewGuid();
        var personId = Guid.NewGuid();
        var newUserId = Guid.NewGuid();
        dbContext.PersonAccountReferences.Add(
            new PersonAccountReference(tenantId, personId, Guid.NewGuid(), true, Earlier));
        await dbContext.SaveChangesAsync();
        var eventData = CreateData(tenantId: tenantId, personId: personId,
            userId: newUserId, occurredAtUtc: Earlier, isActive: false);

        await new PersonAccountReferenceStore(dbContext, new NotificationStore(dbContext))
            .SaveAsync(eventData, CancellationToken.None);

        var reference = Assert.Single(await dbContext.PersonAccountReferences.AsNoTracking().ToListAsync());
        Assert.Equal(newUserId, reference.UserId);
        Assert.False(reference.IsActive);
        Assert.Equal(Earlier, reference.SourceOccurredAtUtc);
        Assert.Single(await dbContext.InboxMessages.AsNoTracking().ToListAsync());
    }

    private static async Task<SqliteConnection> OpenConnectionAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        return connection;
    }

    private static DbContextOptions<NotificationsDbContext> CreateOptions(SqliteConnection connection) =>
        new DbContextOptionsBuilder<NotificationsDbContext>().UseSqlite(connection).Options;

    private static PersonAccountReferenceEventData CreateData(
        Guid? eventId = null,
        Guid? tenantId = null,
        Guid? personId = null,
        Guid? userId = null,
        DateTime? occurredAtUtc = null,
        bool isActive = true,
        string? eventType = null) =>
        new(
            eventId ?? Guid.NewGuid(),
            Guid.NewGuid(),
            tenantId ?? Guid.NewGuid(),
            personId ?? Guid.NewGuid(),
            userId ?? Guid.NewGuid(),
            occurredAtUtc ?? Earlier,
            eventType ?? (isActive
                ? "PersonAccountLinkedIntegrationEvent.v1"
                : "PersonAccountUnlinkedIntegrationEvent.v1"),
            "SIA.AcademicStaffService",
            isActive);

    private static NotificationEventData CreateApprovalData(Guid tenantId) => new(
        Guid.NewGuid(),
        SchedulingIntegrationEventTypes.AcademicLoadApprovedV1,
        "SIA.SchedulingService",
        tenantId,
        Guid.NewGuid(),
        Earlier,
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        1,
        "Aprobada");
}
