using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SIA.AcademicStaffService.Contracts.IntegrationEvents;
using SIA.NotificationsService.Application.Models.Notifications;
using SIA.NotificationsService.Domain.References;
using SIA.NotificationsService.Infrastructure.Persistence;
using SIA.NotificationsService.Infrastructure.Persistence.DataStores;
using SIA.NotificationsService.Infrastructure.Persistence.Entities;
using SIA.SchedulingService.Contracts.IntegrationEvents;

namespace SIA.NotificationsService.Tests.Infrastructure.Persistence.DataStores;

public sealed class PendingNotificationResolutionTests
{
    private static readonly DateTime Earlier = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = new(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task SaveAsync_WithoutDivisionHeadReference_ShouldPersistPendingAcrossContexts()
    {
        await using var connection = await OpenConnectionAsync();
        var options = CreateOptions(connection);
        var eventData = CreateApprovalData();

        await using (var dbContext = new NotificationsDbContext(options))
        {
            await dbContext.Database.EnsureCreatedAsync();

            Assert.True(await new NotificationStore(dbContext)
                .SaveAsync(eventData, CancellationToken.None));
        }

        await using var verificationContext = new NotificationsDbContext(options);
        var notification = Assert.Single(
            await verificationContext.NotificationRecords.AsNoTracking().ToListAsync());
        var inbox = Assert.Single(await verificationContext.InboxMessages.AsNoTracking().ToListAsync());

        Assert.True(notification.IsPending);
        Assert.Null(notification.RecipientUserId);
        Assert.Null(notification.GeneratedAtUtc);
        Assert.Equal(eventData.Message, notification.Message);
        Assert.Equal(eventData.EventId, inbox.Id);
        Assert.NotNull(inbox.ProcessedAtUtc);
    }

    [Fact]
    public async Task SaveAsync_WithoutPersonAccountReference_ShouldPersistPending()
    {
        await using var connection = await OpenConnectionAsync();
        await using var dbContext = new NotificationsDbContext(CreateOptions(connection));
        await dbContext.Database.EnsureCreatedAsync();
        var eventData = CreateApprovalData();
        dbContext.DivisionHeadReferences.Add(new DivisionHeadReference(
            eventData.TenantId,
            eventData.DivisionHeadId,
            Guid.NewGuid(),
            Earlier));
        await dbContext.SaveChangesAsync();

        await new NotificationStore(dbContext).SaveAsync(eventData, CancellationToken.None);

        var notification = Assert.Single(await dbContext.NotificationRecords.AsNoTracking().ToListAsync());
        Assert.True(notification.IsPending);
        Assert.Null(notification.RecipientUserId);
        Assert.Null(notification.GeneratedAtUtc);
    }

    [Fact]
    public async Task SaveAsync_WithInactiveAccountReference_ShouldNotUseItsUserId()
    {
        await using var connection = await OpenConnectionAsync();
        await using var dbContext = new NotificationsDbContext(CreateOptions(connection));
        await dbContext.Database.EnsureCreatedAsync();
        var eventData = CreateApprovalData();
        var personId = Guid.NewGuid();
        var inactiveUserId = Guid.NewGuid();
        dbContext.DivisionHeadReferences.Add(new DivisionHeadReference(
            eventData.TenantId,
            eventData.DivisionHeadId,
            personId,
            Earlier));
        dbContext.PersonAccountReferences.Add(new PersonAccountReference(
            eventData.TenantId,
            personId,
            inactiveUserId,
            false,
            Later));
        await dbContext.SaveChangesAsync();

        await new NotificationStore(dbContext).SaveAsync(eventData, CancellationToken.None);

        var notification = Assert.Single(await dbContext.NotificationRecords.AsNoTracking().ToListAsync());
        Assert.True(notification.IsPending);
        Assert.Null(notification.RecipientUserId);
        Assert.Null(notification.GeneratedAtUtc);
    }

    [Fact]
    public async Task SaveAsync_WithReferencesFromAnotherTenant_ShouldRemainPending()
    {
        await using var connection = await OpenConnectionAsync();
        await using var dbContext = new NotificationsDbContext(CreateOptions(connection));
        await dbContext.Database.EnsureCreatedAsync();
        var eventData = CreateApprovalData();
        var otherTenantId = Guid.NewGuid();
        var personId = Guid.NewGuid();
        dbContext.DivisionHeadReferences.Add(new DivisionHeadReference(
            otherTenantId,
            eventData.DivisionHeadId,
            personId,
            Earlier));
        dbContext.PersonAccountReferences.Add(new PersonAccountReference(
            otherTenantId,
            personId,
            Guid.NewGuid(),
            true,
            Earlier));
        await dbContext.SaveChangesAsync();

        await new NotificationStore(dbContext).SaveAsync(eventData, CancellationToken.None);

        var notification = Assert.Single(await dbContext.NotificationRecords.AsNoTracking().ToListAsync());
        Assert.Equal(eventData.TenantId, notification.TenantId);
        Assert.True(notification.IsPending);
        Assert.Null(notification.RecipientUserId);
    }

    [Fact]
    public async Task DivisionHeadReferenceArrival_ShouldResolvePendingNotification()
    {
        await using var connection = await OpenConnectionAsync();
        await using var dbContext = new NotificationsDbContext(CreateOptions(connection));
        await dbContext.Database.EnsureCreatedAsync();
        var eventData = CreateApprovalData();
        var personId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        dbContext.PersonAccountReferences.Add(new PersonAccountReference(
            eventData.TenantId,
            personId,
            userId,
            true,
            Earlier));
        await dbContext.SaveChangesAsync();
        var notificationStore = new NotificationStore(dbContext);
        await notificationStore.SaveAsync(eventData, CancellationToken.None);

        var generationStartedAtUtc = DateTime.UtcNow;
        var savedReference = await new DivisionHeadReferenceStore(dbContext, notificationStore)
            .SaveAsync(CreateDivisionHeadData(eventData, personId), CancellationToken.None);

        var notification = Assert.Single(await dbContext.NotificationRecords.AsNoTracking().ToListAsync());
        Assert.True(savedReference);
        Assert.Equal(userId, notification.RecipientUserId);
        Assert.False(notification.IsPending);
        Assert.InRange(notification.GeneratedAtUtc!.Value, generationStartedAtUtc, DateTime.UtcNow);
        Assert.Equal(2, await dbContext.InboxMessages.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task PersonAccountLinkedArrival_ShouldResolvePendingNotification()
    {
        await using var connection = await OpenConnectionAsync();
        await using var dbContext = new NotificationsDbContext(CreateOptions(connection));
        await dbContext.Database.EnsureCreatedAsync();
        var eventData = CreateApprovalData();
        var personId = Guid.NewGuid();
        dbContext.DivisionHeadReferences.Add(new DivisionHeadReference(
            eventData.TenantId,
            eventData.DivisionHeadId,
            personId,
            Earlier));
        await dbContext.SaveChangesAsync();
        var notificationStore = new NotificationStore(dbContext);
        await notificationStore.SaveAsync(eventData, CancellationToken.None);
        var userId = Guid.NewGuid();

        await new PersonAccountReferenceStore(dbContext, notificationStore)
            .SaveAsync(CreatePersonAccountData(eventData, personId, userId, isActive: true), CancellationToken.None);

        var notification = Assert.Single(await dbContext.NotificationRecords.AsNoTracking().ToListAsync());
        Assert.Equal(userId, notification.RecipientUserId);
        Assert.False(notification.IsPending);
        Assert.Equal(2, await dbContext.InboxMessages.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task PersonAccountUnlinkedArrival_ShouldKeepNotificationPendingInsteadOfUsingInactiveUser()
    {
        await using var connection = await OpenConnectionAsync();
        await using var dbContext = new NotificationsDbContext(CreateOptions(connection));
        await dbContext.Database.EnsureCreatedAsync();
        var eventData = CreateApprovalData();
        var personId = Guid.NewGuid();
        dbContext.DivisionHeadReferences.Add(new DivisionHeadReference(
            eventData.TenantId,
            eventData.DivisionHeadId,
            personId,
            Earlier));
        await dbContext.SaveChangesAsync();
        var notificationStore = new NotificationStore(dbContext);
        await notificationStore.SaveAsync(eventData, CancellationToken.None);
        var unlinkedUserId = Guid.NewGuid();

        await new PersonAccountReferenceStore(dbContext, notificationStore)
            .SaveAsync(CreatePersonAccountData(eventData, personId, unlinkedUserId, isActive: false), CancellationToken.None);

        var notification = Assert.Single(await dbContext.NotificationRecords.AsNoTracking().ToListAsync());
        var accountReference = Assert.Single(await dbContext.PersonAccountReferences.AsNoTracking().ToListAsync());
        Assert.False(accountReference.IsActive);
        Assert.Equal(unlinkedUserId, accountReference.UserId);
        Assert.True(notification.IsPending);
        Assert.Null(notification.RecipientUserId);
        Assert.Null(notification.GeneratedAtUtc);
        Assert.Equal(2, await dbContext.InboxMessages.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task RepeatedDivisionHeadEvent_ShouldRetryPendingNotificationWithoutDuplicateInbox()
    {
        await using var connection = await OpenConnectionAsync();
        await using var dbContext = new NotificationsDbContext(CreateOptions(connection));
        await dbContext.Database.EnsureCreatedAsync();
        var eventData = CreateApprovalData();
        var notificationStore = new NotificationStore(dbContext);
        await notificationStore.SaveAsync(eventData, CancellationToken.None);

        var personId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var divisionHeadEvent = CreateDivisionHeadData(eventData, personId);
        var processedReferenceInbox = new InboxMessage(
            divisionHeadEvent.EventId,
            divisionHeadEvent.EventType,
            divisionHeadEvent.SourceService,
            divisionHeadEvent.TenantId,
            divisionHeadEvent.CorrelationId);
        processedReferenceInbox.MarkAsProcessed();
        dbContext.DivisionHeadReferences.Add(new DivisionHeadReference(
            eventData.TenantId,
            eventData.DivisionHeadId,
            personId,
            Earlier));
        dbContext.PersonAccountReferences.Add(new PersonAccountReference(
            eventData.TenantId,
            personId,
            userId,
            true,
            Earlier));
        dbContext.InboxMessages.Add(processedReferenceInbox);
        await dbContext.SaveChangesAsync();

        var savedReference = await new DivisionHeadReferenceStore(dbContext, notificationStore)
            .SaveAsync(divisionHeadEvent, CancellationToken.None);

        var notification = Assert.Single(await dbContext.NotificationRecords.AsNoTracking().ToListAsync());
        Assert.False(savedReference);
        Assert.Equal(userId, notification.RecipientUserId);
        Assert.False(notification.IsPending);
        Assert.Equal(2, await dbContext.InboxMessages.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task SaveAsync_WithDuplicateApprovalAfterGeneration_ShouldNotGenerateTwice()
    {
        await using var connection = await OpenConnectionAsync();
        await using var dbContext = new NotificationsDbContext(CreateOptions(connection));
        await dbContext.Database.EnsureCreatedAsync();
        var eventData = CreateApprovalData();
        var personId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        dbContext.DivisionHeadReferences.Add(new DivisionHeadReference(
            eventData.TenantId,
            eventData.DivisionHeadId,
            personId,
            Earlier));
        dbContext.PersonAccountReferences.Add(new PersonAccountReference(
            eventData.TenantId,
            personId,
            userId,
            true,
            Earlier));
        await dbContext.SaveChangesAsync();
        var store = new NotificationStore(dbContext);

        Assert.True(await store.SaveAsync(eventData, CancellationToken.None));
        var generatedAtUtc = (await dbContext.NotificationRecords.AsNoTracking().SingleAsync())
            .GeneratedAtUtc;
        Assert.False(await store.SaveAsync(eventData, CancellationToken.None));

        var notification = Assert.Single(await dbContext.NotificationRecords.AsNoTracking().ToListAsync());
        Assert.Equal(userId, notification.RecipientUserId);
        Assert.Equal(generatedAtUtc, notification.GeneratedAtUtc);
        Assert.Equal(1, await dbContext.InboxMessages.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task DivisionHeadArrival_WhenInboxInsertFails_ShouldRollbackReferenceAndGeneration()
    {
        await using var connection = await OpenConnectionAsync();
        await using var dbContext = new NotificationsDbContext(CreateOptions(connection));
        await dbContext.Database.EnsureCreatedAsync();
        var eventData = CreateApprovalData();
        var personId = Guid.NewGuid();
        dbContext.PersonAccountReferences.Add(new PersonAccountReference(
            eventData.TenantId,
            personId,
            Guid.NewGuid(),
            true,
            Earlier));
        await dbContext.SaveChangesAsync();
        var notificationStore = new NotificationStore(dbContext);
        await notificationStore.SaveAsync(eventData, CancellationToken.None);
        await dbContext.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER FailReferenceInboxInsert
            BEFORE INSERT ON InboxMessages
            WHEN NEW.EventType = 'DivisionHeadCreatedIntegrationEvent.v1'
            BEGIN SELECT RAISE(ABORT, 'Reference inbox insert rejected'); END;
            """);

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            new DivisionHeadReferenceStore(dbContext, notificationStore)
                .SaveAsync(CreateDivisionHeadData(eventData, personId), CancellationToken.None));

        var notification = Assert.Single(await dbContext.NotificationRecords.AsNoTracking().ToListAsync());
        Assert.True(notification.IsPending);
        Assert.Null(notification.RecipientUserId);
        Assert.Null(notification.GeneratedAtUtc);
        Assert.Empty(await dbContext.DivisionHeadReferences.AsNoTracking().ToListAsync());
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

    private static NotificationEventData CreateApprovalData(
        Guid? eventId = null,
        Guid? tenantId = null,
        Guid? divisionHeadId = null) =>
        new(
            eventId ?? Guid.NewGuid(),
            SchedulingIntegrationEventTypes.AcademicLoadApprovedV1,
            "SIA.SchedulingService",
            tenantId ?? Guid.NewGuid(),
            Guid.NewGuid(),
            Earlier,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            divisionHeadId ?? Guid.NewGuid(),
            1,
            "La carga académica fue aprobada. Las cargas están disponibles para iniciar la generación de horarios.");

    private static DivisionHeadReferenceEventData CreateDivisionHeadData(
        NotificationEventData eventData,
        Guid personId) =>
        new(
            Guid.NewGuid(),
            AcademicStaffIntegrationEventTypes.DivisionHeadCreatedV1,
            "SIA.AcademicStaffService",
            eventData.TenantId,
            Guid.NewGuid(),
            eventData.DivisionHeadId,
            personId,
            Later);

    private static PersonAccountReferenceEventData CreatePersonAccountData(
        NotificationEventData eventData,
        Guid personId,
        Guid userId,
        bool isActive) =>
        new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            eventData.TenantId,
            personId,
            userId,
            Later,
            isActive
                ? "PersonAccountLinkedIntegrationEvent.v1"
                : "PersonAccountUnlinkedIntegrationEvent.v1",
            "SIA.AcademicStaffService",
            isActive);
}
