using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIA.AcademicStaffService.Contracts.IntegrationEvents;
using SIA.NotificationsService.Application.Interfaces.DataStores;
using SIA.NotificationsService.Application.Models.Notifications;
using SIA.NotificationsService.Infrastructure.Persistence;
using SIA.NotificationsService.Infrastructure.Persistence.DataStores;
using SIA.NotificationsService.Infrastructure.Persistence.Entities;
using SIA.NotificationsService.IntegrationTests.Infrastructure;
using SIA.SchedulingService.Contracts.IntegrationEvents;

namespace SIA.NotificationsService.IntegrationTests.Persistence;

public sealed class NotificationStoreIntegrationTests : IDisposable
{
    private static readonly DateTime OccurredAtUtc = new(2026, 12, 18, 10, 0, 0, DateTimeKind.Utc);

    private readonly NotificationsApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task SaveAsync_WithBothReferences_ShouldPersistGeneratedNotificationAndInbox()
    {
        await _factory.InitializeDatabaseAsync();
        var eventData = CreateApprovalData();
        var personId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        await SaveDivisionHeadReferenceAsync(eventData.TenantId, eventData.DivisionHeadId, personId);
        await SavePersonAccountReferenceAsync(eventData.TenantId, personId, userId, isActive: true);

        bool result;
        using (var scope = _factory.CreateScope())
        {
            result = await GetNotificationStore(scope).SaveAsync(eventData, CancellationToken.None);
        }

        using var verificationScope = _factory.CreateScope();
        var dbContext = verificationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var notification = await dbContext.NotificationRecords.AsNoTracking()
            .SingleAsync(record => record.SourceEventId == eventData.EventId);
        var inbox = await dbContext.InboxMessages.AsNoTracking()
            .SingleAsync(message => message.Id == eventData.EventId);

        Assert.True(result);
        Assert.Equal(eventData.TenantId, notification.TenantId);
        Assert.Equal(eventData.CorrelationId, notification.CorrelationId);
        Assert.Equal(eventData.Message, notification.Message);
        Assert.Equal(userId, notification.RecipientUserId);
        var generatedAtUtc = notification.GeneratedAtUtc!.Value;
        Assert.NotEqual(default, generatedAtUtc);
        // SQLite materializes DateTime values as Unspecified; the store assigns UtcNow,
        // so Unspecified is valid here while Local would indicate a timezone conversion.
        Assert.True(generatedAtUtc.Kind is DateTimeKind.Utc or DateTimeKind.Unspecified);
        Assert.False(notification.IsPending);
        Assert.Equal(eventData.TenantId, inbox.TenantId);
        Assert.Equal(eventData.CorrelationId, inbox.CorrelationId);
        Assert.NotNull(inbox.ProcessedAtUtc);
    }

    [Fact]
    public async Task SaveAsync_WithoutDivisionHeadReference_ShouldPersistPendingNotificationAndInbox()
    {
        await _factory.InitializeDatabaseAsync();
        var eventData = CreateApprovalData();

        bool result;
        using (var scope = _factory.CreateScope())
        {
            result = await GetNotificationStore(scope).SaveAsync(eventData, CancellationToken.None);
        }

        using var verificationScope = _factory.CreateScope();
        var dbContext = verificationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var notification = await dbContext.NotificationRecords.AsNoTracking()
            .SingleAsync(record => record.SourceEventId == eventData.EventId);
        var inbox = await dbContext.InboxMessages.AsNoTracking()
            .SingleAsync(message => message.Id == eventData.EventId);

        Assert.True(result);
        Assert.True(notification.IsPending);
        Assert.Null(notification.RecipientUserId);
        Assert.Null(notification.GeneratedAtUtc);
        Assert.NotNull(inbox.ProcessedAtUtc);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SaveAsync_WithoutActiveAccountReference_ShouldPersistPendingNotification(bool seedInactiveAccount)
    {
        await _factory.InitializeDatabaseAsync();
        var eventData = CreateApprovalData();
        var personId = Guid.NewGuid();
        await SaveDivisionHeadReferenceAsync(eventData.TenantId, eventData.DivisionHeadId, personId);

        if (seedInactiveAccount)
        {
            await SavePersonAccountReferenceAsync(
                eventData.TenantId,
                personId,
                Guid.NewGuid(),
                isActive: false);
        }

        using (var scope = _factory.CreateScope())
        {
            Assert.True(await GetNotificationStore(scope).SaveAsync(eventData, CancellationToken.None));
        }

        using var verificationScope = _factory.CreateScope();
        var dbContext = verificationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var notification = await dbContext.NotificationRecords.AsNoTracking()
            .SingleAsync(record => record.SourceEventId == eventData.EventId);
        var inbox = await dbContext.InboxMessages.AsNoTracking()
            .SingleAsync(message => message.Id == eventData.EventId);

        Assert.True(notification.IsPending);
        Assert.Null(notification.RecipientUserId);
        Assert.Null(notification.GeneratedAtUtc);
        Assert.NotNull(inbox.ProcessedAtUtc);
    }

    [Fact]
    public async Task SaveAsync_WithDuplicateEventId_ShouldPersistOnlyOneNotificationAndInbox()
    {
        await _factory.InitializeDatabaseAsync();
        var eventData = CreateApprovalData();
        var personId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        await SaveDivisionHeadReferenceAsync(eventData.TenantId, eventData.DivisionHeadId, personId);
        await SavePersonAccountReferenceAsync(eventData.TenantId, personId, userId, isActive: true);

        bool firstResult;
        bool duplicateResult;
        using (var scope = _factory.CreateScope())
        {
            firstResult = await GetNotificationStore(scope).SaveAsync(eventData, CancellationToken.None);
        }

        DateTime? firstGeneratedAtUtc;
        using (var firstVerificationScope = _factory.CreateScope())
        {
            var firstDbContext = firstVerificationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
            firstGeneratedAtUtc = await firstDbContext.NotificationRecords.AsNoTracking()
                .Where(record => record.SourceEventId == eventData.EventId)
                .Select(record => record.GeneratedAtUtc)
                .SingleAsync();
        }

        using (var duplicateScope = _factory.CreateScope())
        {
            duplicateResult = await GetNotificationStore(duplicateScope)
                .SaveAsync(eventData, CancellationToken.None);
        }

        using var verificationScope = _factory.CreateScope();
        var dbContext = verificationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var notifications = await dbContext.NotificationRecords.AsNoTracking()
            .Where(record => record.SourceEventId == eventData.EventId)
            .ToListAsync();
        var inboxMessages = await dbContext.InboxMessages.AsNoTracking()
            .Where(message => message.Id == eventData.EventId)
            .ToListAsync();
        var notification = Assert.Single(notifications);

        Assert.True(firstResult);
        Assert.False(duplicateResult);
        Assert.Single(inboxMessages);
        Assert.Equal(userId, notification.RecipientUserId);
        Assert.NotNull(notification.GeneratedAtUtc);
        Assert.Equal(firstGeneratedAtUtc, notification.GeneratedAtUtc);
    }

    [Fact]
    public async Task SaveAsync_WithRelatedReferencesFromOtherTenants_ShouldNotResolveAcrossTenants()
    {
        await _factory.InitializeDatabaseAsync();
        var tenantId = Guid.NewGuid();
        var otherTenantId = Guid.NewGuid();

        var headReferenceFromOtherTenant = CreateApprovalData(tenantId: otherTenantId);
        var headReferencePersonId = Guid.NewGuid();
        await SaveDivisionHeadReferenceAsync(
            otherTenantId,
            headReferenceFromOtherTenant.DivisionHeadId,
            headReferencePersonId);
        await SavePersonAccountReferenceAsync(tenantId, headReferencePersonId, Guid.NewGuid(), isActive: true);
        var headReferenceApproval = CreateApprovalData(
            tenantId: tenantId,
            divisionHeadId: headReferenceFromOtherTenant.DivisionHeadId);

        var accountReferenceApproval = CreateApprovalData(tenantId: tenantId);
        var accountReferencePersonId = Guid.NewGuid();
        await SaveDivisionHeadReferenceAsync(
            tenantId,
            accountReferenceApproval.DivisionHeadId,
            accountReferencePersonId);
        await SavePersonAccountReferenceAsync(
            otherTenantId,
            accountReferencePersonId,
            Guid.NewGuid(),
            isActive: true);

        using (var scope = _factory.CreateScope())
        {
            var store = GetNotificationStore(scope);
            Assert.True(await store.SaveAsync(headReferenceApproval, CancellationToken.None));
            Assert.True(await store.SaveAsync(accountReferenceApproval, CancellationToken.None));
        }

        using var verificationScope = _factory.CreateScope();
        var dbContext = verificationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        foreach (var eventData in new[] { headReferenceApproval, accountReferenceApproval })
        {
            var notification = await dbContext.NotificationRecords.AsNoTracking()
                .SingleAsync(record => record.SourceEventId == eventData.EventId);
            var inbox = await dbContext.InboxMessages.AsNoTracking()
                .SingleAsync(message => message.Id == eventData.EventId);

            Assert.Equal(tenantId, notification.TenantId);
            Assert.True(notification.IsPending);
            Assert.Null(notification.RecipientUserId);
            Assert.Null(notification.GeneratedAtUtc);
            Assert.Equal(tenantId, inbox.TenantId);
            Assert.NotNull(inbox.ProcessedAtUtc);
        }
    }

    private async Task SaveDivisionHeadReferenceAsync(Guid tenantId, Guid divisionHeadId, Guid personId)
    {
        using var scope = _factory.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IDivisionHeadReferenceStore>();
        Assert.IsType<DivisionHeadReferenceStore>(store);
        Assert.True(await store.SaveAsync(
            new DivisionHeadReferenceEventData(
                Guid.NewGuid(),
                AcademicStaffIntegrationEventTypes.DivisionHeadCreatedV1,
                "SIA.AcademicStaffService",
                tenantId,
                Guid.NewGuid(),
                divisionHeadId,
                personId,
                OccurredAtUtc),
            CancellationToken.None));
    }

    private async Task SavePersonAccountReferenceAsync(
        Guid tenantId,
        Guid personId,
        Guid userId,
        bool isActive)
    {
        using var scope = _factory.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IPersonAccountReferenceStore>();
        Assert.IsType<PersonAccountReferenceStore>(store);
        Assert.True(await store.SaveAsync(
            new PersonAccountReferenceEventData(
                Guid.NewGuid(),
                Guid.NewGuid(),
                tenantId,
                personId,
                userId,
                OccurredAtUtc,
                isActive
                    ? AcademicStaffIntegrationEventTypes.PersonAccountLinkedV1
                    : AcademicStaffIntegrationEventTypes.PersonAccountUnlinkedV1,
                "SIA.AcademicStaffService",
                isActive),
            CancellationToken.None));
    }

    private static INotificationStore GetNotificationStore(IServiceScope scope)
    {
        var store = scope.ServiceProvider.GetRequiredService<INotificationStore>();
        Assert.IsType<NotificationStore>(store);
        return store;
    }

    private static NotificationEventData CreateApprovalData(
        Guid? tenantId = null,
        Guid? divisionHeadId = null) => new(
        Guid.NewGuid(),
        SchedulingIntegrationEventTypes.AcademicLoadApprovedV1,
        "SIA.SchedulingService",
        tenantId ?? Guid.NewGuid(),
        Guid.NewGuid(),
        OccurredAtUtc,
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        divisionHeadId ?? Guid.NewGuid(),
        1,
        "La carga académica fue aprobada y está disponible para iniciar la generación de horarios.");
}
