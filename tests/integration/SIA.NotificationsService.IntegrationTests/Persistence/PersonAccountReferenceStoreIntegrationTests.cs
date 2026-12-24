using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIA.AcademicStaffService.Contracts.IntegrationEvents;
using SIA.NotificationsService.Application.Interfaces.DataStores;
using SIA.NotificationsService.Application.Models.Notifications;
using SIA.NotificationsService.Domain.References;
using SIA.NotificationsService.Infrastructure.Persistence;
using SIA.NotificationsService.Infrastructure.Persistence.DataStores;
using SIA.NotificationsService.Infrastructure.Persistence.Entities;
using SIA.NotificationsService.IntegrationTests.Infrastructure;
using SIA.SchedulingService.Contracts.IntegrationEvents;

namespace SIA.NotificationsService.IntegrationTests.Persistence;

public sealed class PersonAccountReferenceStoreIntegrationTests : IDisposable
{
    private static readonly DateTime Earlier = new(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = new(2026, 12, 18, 9, 0, 0, DateTimeKind.Utc);

    private readonly NotificationsApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task SaveAsync_WithNewLinkedEvent_ShouldPersistActiveProjectionAndProcessedInbox()
    {
        await _factory.InitializeDatabaseAsync();
        var eventData = CreateEventData(isActive: true);

        bool result;
        using (var scope = _factory.CreateScope())
        {
            result = await GetStore(scope).SaveAsync(eventData, CancellationToken.None);
        }

        using var verificationScope = _factory.CreateScope();
        var db = verificationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var reference = await db.PersonAccountReferences.AsNoTracking()
            .SingleAsync(item => item.TenantId == eventData.TenantId && item.PersonId == eventData.PersonId);
        var inbox = await db.InboxMessages.AsNoTracking()
            .SingleAsync(item => item.Id == eventData.EventId);

        Assert.True(result);
        Assert.Equal(eventData.TenantId, reference.TenantId);
        Assert.Equal(eventData.PersonId, reference.PersonId);
        Assert.Equal(eventData.UserId, reference.UserId);
        Assert.True(reference.IsActive);
        Assert.Equal(eventData.OccurredAtUtc, reference.SourceOccurredAtUtc);
        Assert.Equal(eventData.EventType, inbox.EventType);
        Assert.Equal(eventData.SourceService, inbox.SourceService);
        Assert.Equal(eventData.TenantId, inbox.TenantId);
        Assert.Equal(eventData.CorrelationId, inbox.CorrelationId);
        Assert.NotNull(inbox.ProcessedAtUtc);
    }

    [Fact]
    public async Task SaveAsync_WithNewUnlinkedEvent_ShouldKeepUserAndDeactivateReference()
    {
        await _factory.InitializeDatabaseAsync();
        var linkedEvent = CreateEventData(isActive: true);
        var unlinkedEvent = linkedEvent with
        {
            EventId = Guid.NewGuid(),
            CorrelationId = Guid.NewGuid(),
            OccurredAtUtc = Later,
            EventType = AcademicStaffIntegrationEventTypes.PersonAccountUnlinkedV1,
            IsActive = false
        };

        using (var scope = _factory.CreateScope())
        {
            var store = GetStore(scope);
            Assert.True(await store.SaveAsync(linkedEvent, CancellationToken.None));
            Assert.True(await store.SaveAsync(unlinkedEvent, CancellationToken.None));
        }

        using var verificationScope = _factory.CreateScope();
        var db = verificationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var reference = await db.PersonAccountReferences.AsNoTracking()
            .SingleAsync(item => item.TenantId == linkedEvent.TenantId
                && item.PersonId == linkedEvent.PersonId);
        var unlinkedInbox = await db.InboxMessages.AsNoTracking()
            .SingleAsync(item => item.Id == unlinkedEvent.EventId);
        var eventIds = new[] { linkedEvent.EventId, unlinkedEvent.EventId };

        Assert.Equal(linkedEvent.UserId, reference.UserId);
        Assert.False(reference.IsActive);
        Assert.Equal(Later, reference.SourceOccurredAtUtc);
        Assert.Equal(2, await db.InboxMessages.AsNoTracking()
            .CountAsync(item => eventIds.Contains(item.Id)));
        Assert.NotNull(unlinkedInbox.ProcessedAtUtc);
    }

    [Fact]
    public async Task SaveAsync_WithOlderEvent_ShouldKeepNewerProjectionAndRecordOlderEventInInbox()
    {
        await _factory.InitializeDatabaseAsync();
        var latestEvent = CreateEventData(isActive: true, occurredAtUtc: Later);
        var olderEvent = latestEvent with
        {
            EventId = Guid.NewGuid(),
            CorrelationId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            IsActive = false,
            EventType = AcademicStaffIntegrationEventTypes.PersonAccountUnlinkedV1,
            OccurredAtUtc = Earlier
        };

        using (var scope = _factory.CreateScope())
        {
            var store = GetStore(scope);
            Assert.True(await store.SaveAsync(latestEvent, CancellationToken.None));
            Assert.True(await store.SaveAsync(olderEvent, CancellationToken.None));
        }

        using var verificationScope = _factory.CreateScope();
        var db = verificationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var reference = await db.PersonAccountReferences.AsNoTracking()
            .SingleAsync(item => item.TenantId == latestEvent.TenantId
                && item.PersonId == latestEvent.PersonId);
        var inbox = await db.InboxMessages.AsNoTracking()
            .SingleAsync(item => item.Id == olderEvent.EventId);
        var eventIds = new[] { latestEvent.EventId, olderEvent.EventId };

        Assert.Equal(latestEvent.UserId, reference.UserId);
        Assert.True(reference.IsActive);
        Assert.Equal(Later, reference.SourceOccurredAtUtc);
        Assert.Equal(2, await db.InboxMessages.AsNoTracking()
            .CountAsync(item => eventIds.Contains(item.Id)));
        Assert.NotNull(inbox.ProcessedAtUtc);
    }

    [Fact]
    public async Task SaveAsync_WithDuplicateEventAndSamePayload_ShouldNotChangeProjectionOrDuplicateInbox()
    {
        await _factory.InitializeDatabaseAsync();
        var eventData = CreateEventData(isActive: true);

        bool firstResult;
        bool duplicateResult;
        using (var firstScope = _factory.CreateScope())
        {
            firstResult = await GetStore(firstScope).SaveAsync(eventData, CancellationToken.None);
        }

        using (var duplicateScope = _factory.CreateScope())
        {
            duplicateResult = await GetStore(duplicateScope).SaveAsync(eventData, CancellationToken.None);
        }

        using var verificationScope = _factory.CreateScope();
        var db = verificationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var reference = await db.PersonAccountReferences.AsNoTracking()
            .SingleAsync(item => item.TenantId == eventData.TenantId
                && item.PersonId == eventData.PersonId);
        var inbox = await db.InboxMessages.AsNoTracking()
            .Where(item => item.Id == eventData.EventId)
            .ToListAsync();

        Assert.True(firstResult);
        Assert.False(duplicateResult);
        Assert.Equal(eventData.UserId, reference.UserId);
        Assert.Equal(eventData.IsActive, reference.IsActive);
        Assert.Equal(eventData.OccurredAtUtc, reference.SourceOccurredAtUtc);
        Assert.Single(inbox);
    }

    [Fact]
    public async Task SaveAsync_WithDuplicateEventAndDifferentPayload_ShouldNotChangeProjectionOrDuplicateInbox()
    {
        await _factory.InitializeDatabaseAsync();
        var originalEvent = CreateEventData(isActive: true);
        var duplicateEvent = originalEvent with
        {
            UserId = Guid.NewGuid(),
            IsActive = false,
            EventType = AcademicStaffIntegrationEventTypes.PersonAccountUnlinkedV1,
            CorrelationId = Guid.NewGuid(),
            OccurredAtUtc = Later
        };

        using (var scope = _factory.CreateScope())
        {
            var store = GetStore(scope);
            Assert.True(await store.SaveAsync(originalEvent, CancellationToken.None));
            Assert.False(await store.SaveAsync(duplicateEvent, CancellationToken.None));
        }

        using var verificationScope = _factory.CreateScope();
        var db = verificationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var reference = await db.PersonAccountReferences.AsNoTracking()
            .SingleAsync(item => item.TenantId == originalEvent.TenantId
                && item.PersonId == originalEvent.PersonId);
        var inbox = await db.InboxMessages.AsNoTracking()
            .Where(item => item.Id == originalEvent.EventId)
            .ToListAsync();

        Assert.Equal(originalEvent.TenantId, reference.TenantId);
        Assert.Equal(originalEvent.PersonId, reference.PersonId);
        Assert.Equal(originalEvent.UserId, reference.UserId);
        Assert.True(reference.IsActive);
        Assert.Equal(originalEvent.OccurredAtUtc, reference.SourceOccurredAtUtc);
        Assert.Single(inbox);
    }

    [Fact]
    public async Task SaveAsync_WithSamePersonInDifferentTenants_ShouldKeepSeparateProjections()
    {
        await _factory.InitializeDatabaseAsync();
        var personId = Guid.NewGuid();
        var firstTenantEvent = CreateEventData(tenantId: Guid.NewGuid(), personId: personId, isActive: true);
        var secondTenantEvent = CreateEventData(tenantId: Guid.NewGuid(), personId: personId, isActive: true);

        using (var scope = _factory.CreateScope())
        {
            var store = GetStore(scope);
            Assert.True(await store.SaveAsync(firstTenantEvent, CancellationToken.None));
            Assert.True(await store.SaveAsync(secondTenantEvent, CancellationToken.None));
        }

        using var verificationScope = _factory.CreateScope();
        var db = verificationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var references = await db.PersonAccountReferences.AsNoTracking()
            .Where(item => item.PersonId == personId)
            .ToListAsync();

        Assert.Equal(2, references.Count);
        Assert.Contains(references, item => item.TenantId == firstTenantEvent.TenantId
            && item.UserId == firstTenantEvent.UserId);
        Assert.Contains(references, item => item.TenantId == secondTenantEvent.TenantId
            && item.UserId == secondTenantEvent.UserId);
    }

    [Fact]
    public async Task SaveAsync_WithNewLinkedEvent_ShouldResolvePendingNotification()
    {
        await _factory.InitializeDatabaseAsync();
        var tenantId = Guid.NewGuid();
        var divisionHeadId = Guid.NewGuid();
        var personId = Guid.NewGuid();
        await SaveDivisionHeadReferenceAsync(tenantId, divisionHeadId, personId);
        var approval = await SavePendingApprovalAsync(tenantId, divisionHeadId);
        var linkedEvent = CreateEventData(tenantId: tenantId, personId: personId, isActive: true);

        using (var scope = _factory.CreateScope())
        {
            Assert.True(await GetStore(scope).SaveAsync(linkedEvent, CancellationToken.None));
        }

        using var verificationScope = _factory.CreateScope();
        var db = verificationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var notification = await db.NotificationRecords.AsNoTracking()
            .SingleAsync(item => item.TenantId == tenantId
                && item.SourceEventId == approval.EventId);
        var reference = await db.PersonAccountReferences.AsNoTracking()
            .SingleAsync(item => item.TenantId == linkedEvent.TenantId
                && item.PersonId == linkedEvent.PersonId);
        var inbox = await db.InboxMessages.AsNoTracking()
            .SingleAsync(item => item.Id == linkedEvent.EventId);

        Assert.Equal(linkedEvent.UserId, reference.UserId);
        Assert.True(reference.IsActive);
        Assert.Equal(linkedEvent.UserId, notification.RecipientUserId);
        Assert.False(notification.IsPending);
        Assert.NotNull(notification.GeneratedAtUtc);
        Assert.NotNull(inbox.ProcessedAtUtc);
    }

    [Fact]
    public async Task SaveAsync_WithDuplicateDifferentPayload_ShouldResolvePendingUsingPersistedAccountState()
    {
        await _factory.InitializeDatabaseAsync();
        var tenantId = Guid.NewGuid();
        var divisionHeadId = Guid.NewGuid();
        var personId = Guid.NewGuid();
        await SaveDivisionHeadReferenceAsync(tenantId, divisionHeadId, personId);
        var approval = await SavePendingApprovalAsync(tenantId, divisionHeadId);
        var originalEvent = CreateEventData(tenantId: tenantId, personId: personId, isActive: true);
        await SeedAccountReferenceAndInboxAsync(originalEvent);
        var duplicateEvent = originalEvent with
        {
            UserId = Guid.NewGuid(),
            IsActive = false,
            EventType = AcademicStaffIntegrationEventTypes.PersonAccountUnlinkedV1,
            CorrelationId = Guid.NewGuid(),
            OccurredAtUtc = Later
        };

        using (var scope = _factory.CreateScope())
        {
            Assert.False(await GetStore(scope).SaveAsync(duplicateEvent, CancellationToken.None));
        }

        using var verificationScope = _factory.CreateScope();
        var db = verificationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var reference = await db.PersonAccountReferences.AsNoTracking()
            .SingleAsync(item => item.TenantId == originalEvent.TenantId
                && item.PersonId == originalEvent.PersonId);
        var notification = await db.NotificationRecords.AsNoTracking()
            .SingleAsync(item => item.TenantId == tenantId
                && item.SourceEventId == approval.EventId);
        var inbox = await db.InboxMessages.AsNoTracking()
            .Where(item => item.Id == originalEvent.EventId)
            .ToListAsync();

        Assert.Equal(originalEvent.UserId, reference.UserId);
        Assert.True(reference.IsActive);
        Assert.Equal(originalEvent.OccurredAtUtc, reference.SourceOccurredAtUtc);
        Assert.Equal(originalEvent.UserId, notification.RecipientUserId);
        Assert.False(notification.IsPending);
        Assert.Single(inbox);
    }

    [Fact]
    public async Task SaveAsync_WithInactiveAccount_ShouldKeepPendingNotificationUnresolved()
    {
        await _factory.InitializeDatabaseAsync();
        var tenantId = Guid.NewGuid();
        var divisionHeadId = Guid.NewGuid();
        var personId = Guid.NewGuid();
        await SaveDivisionHeadReferenceAsync(tenantId, divisionHeadId, personId);
        var approval = await SavePendingApprovalAsync(tenantId, divisionHeadId);
        var unlinkedEvent = CreateEventData(
            tenantId: tenantId,
            personId: personId,
            isActive: false,
            eventType: AcademicStaffIntegrationEventTypes.PersonAccountUnlinkedV1);

        using (var scope = _factory.CreateScope())
        {
            Assert.True(await GetStore(scope).SaveAsync(unlinkedEvent, CancellationToken.None));
        }

        using var verificationScope = _factory.CreateScope();
        var db = verificationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var reference = await db.PersonAccountReferences.AsNoTracking()
            .SingleAsync(item => item.TenantId == tenantId
                && item.PersonId == personId);
        var notification = await db.NotificationRecords.AsNoTracking()
            .SingleAsync(item => item.TenantId == tenantId
                && item.SourceEventId == approval.EventId);

        Assert.False(reference.IsActive);
        Assert.Equal(unlinkedEvent.UserId, reference.UserId);
        Assert.True(notification.IsPending);
        Assert.Null(notification.RecipientUserId);
        Assert.Null(notification.GeneratedAtUtc);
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
                Earlier),
            CancellationToken.None));
    }

    private async Task<NotificationEventData> SavePendingApprovalAsync(Guid tenantId, Guid divisionHeadId)
    {
        var approval = CreateApprovalData(tenantId, divisionHeadId);
        using var scope = _factory.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<INotificationStore>();
        Assert.IsType<NotificationStore>(store);
        Assert.True(await store.SaveAsync(approval, CancellationToken.None));
        return approval;
    }

    private async Task SeedAccountReferenceAndInboxAsync(PersonAccountReferenceEventData eventData)
    {
        using var scope = _factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        db.PersonAccountReferences.Add(new PersonAccountReference(
            eventData.TenantId,
            eventData.PersonId,
            eventData.UserId,
            eventData.IsActive,
            eventData.OccurredAtUtc));
        var inbox = new InboxMessage(
            eventData.EventId,
            eventData.EventType,
            eventData.SourceService,
            eventData.TenantId,
            eventData.CorrelationId);
        inbox.MarkAsProcessed();
        db.InboxMessages.Add(inbox);
        await db.SaveChangesAsync();
    }

    private static IPersonAccountReferenceStore GetStore(IServiceScope scope)
    {
        var store = scope.ServiceProvider.GetRequiredService<IPersonAccountReferenceStore>();
        Assert.IsType<PersonAccountReferenceStore>(store);
        return store;
    }

    private static PersonAccountReferenceEventData CreateEventData(
        Guid? tenantId = null,
        Guid? personId = null,
        bool isActive = true,
        DateTime? occurredAtUtc = null,
        string? eventType = null) => new(
        Guid.NewGuid(),
        Guid.NewGuid(),
        tenantId ?? Guid.NewGuid(),
        personId ?? Guid.NewGuid(),
        Guid.NewGuid(),
        occurredAtUtc ?? Earlier,
        eventType ?? (isActive
            ? AcademicStaffIntegrationEventTypes.PersonAccountLinkedV1
            : AcademicStaffIntegrationEventTypes.PersonAccountUnlinkedV1),
        "SIA.AcademicStaffService",
        isActive);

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
        "La carga académica fue aprobada y está disponible para iniciar la generación de horarios.");
}
