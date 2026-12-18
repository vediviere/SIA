using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SIA.NotificationsService.Application.Models.Notifications;
using SIA.NotificationsService.Domain.References;
using SIA.NotificationsService.Infrastructure.Persistence;
using SIA.NotificationsService.Infrastructure.Persistence.DataStores;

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

        var result = await new PersonAccountReferenceStore(dbContext)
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

        await new PersonAccountReferenceStore(dbContext).SaveAsync(eventData, CancellationToken.None);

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

        await new PersonAccountReferenceStore(dbContext).SaveAsync(eventData, CancellationToken.None);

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

        await new PersonAccountReferenceStore(dbContext).SaveAsync(eventData, CancellationToken.None);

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
        var store = new PersonAccountReferenceStore(dbContext);
        var eventData = CreateData();

        Assert.True(await store.SaveAsync(eventData, CancellationToken.None));
        Assert.False(await store.SaveAsync(eventData, CancellationToken.None));
        Assert.Single(await dbContext.PersonAccountReferences.AsNoTracking().ToListAsync());
        Assert.Single(await dbContext.InboxMessages.AsNoTracking().ToListAsync());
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
        var store = new PersonAccountReferenceStore(dbContext);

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

        await new PersonAccountReferenceStore(dbContext).SaveAsync(olderEvent, CancellationToken.None);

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

        await new PersonAccountReferenceStore(dbContext).SaveAsync(eventData, CancellationToken.None);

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
}
