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

public sealed class DivisionHeadReferenceStoreIntegrationTests : IDisposable
{
    private static readonly DateTime Earlier = new(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = new(2026, 12, 18, 9, 0, 0, DateTimeKind.Utc);

    private readonly NotificationsApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task SaveAsync_WithNewEvent_ShouldPersistProjectionAndProcessedInbox()
    {
        await _factory.InitializeDatabaseAsync();
        var eventData = CreateEventData();

        bool result;
        using (var scope = _factory.CreateScope())
        {
            result = await GetStore(scope).SaveAsync(eventData, CancellationToken.None);
        }

        using var verificationScope = _factory.CreateScope();
        var db = verificationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var reference = await db.DivisionHeadReferences.AsNoTracking()
            .SingleAsync(item => item.TenantId == eventData.TenantId
                && item.DivisionHeadId == eventData.DivisionHeadId);
        var inbox = await db.InboxMessages.AsNoTracking()
            .SingleAsync(item => item.Id == eventData.EventId);

        Assert.True(result);
        Assert.Equal(eventData.TenantId, reference.TenantId);
        Assert.Equal(eventData.DivisionHeadId, reference.DivisionHeadId);
        Assert.Equal(eventData.PersonId, reference.PersonId);
        Assert.Equal(eventData.OccurredAtUtc, reference.SourceOccurredAtUtc);
        Assert.Equal(eventData.EventType, inbox.EventType);
        Assert.Equal(eventData.SourceService, inbox.SourceService);
        Assert.Equal(eventData.TenantId, inbox.TenantId);
        Assert.Equal(eventData.CorrelationId, inbox.CorrelationId);
        Assert.NotNull(inbox.ProcessedAtUtc);
    }

    [Fact]
    public async Task SaveAsync_WithOlderEvent_ShouldKeepProjectionAndRecordOlderEventInInbox()
    {
        await _factory.InitializeDatabaseAsync();
        var latestEvent = CreateEventData(occurredAtUtc: Later);
        var olderEvent = latestEvent with
        {
            EventId = Guid.NewGuid(),
            CorrelationId = Guid.NewGuid(),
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
        var reference = await db.DivisionHeadReferences.AsNoTracking()
            .SingleAsync(item => item.TenantId == latestEvent.TenantId
                && item.DivisionHeadId == latestEvent.DivisionHeadId);
        var inbox = await db.InboxMessages.AsNoTracking()
            .SingleAsync(item => item.Id == olderEvent.EventId);
        var eventIds = new[] { latestEvent.EventId, olderEvent.EventId };

        Assert.Equal(latestEvent.PersonId, reference.PersonId);
        Assert.Equal(Later, reference.SourceOccurredAtUtc);
        Assert.Equal(2, await db.InboxMessages.AsNoTracking()
            .CountAsync(item => eventIds.Contains(item.Id)));
        Assert.NotNull(inbox.ProcessedAtUtc);
    }

    [Fact]
    public async Task SaveAsync_WithDuplicateEventAndSamePayload_ShouldNotChangeProjectionOrDuplicateInbox()
    {
        await _factory.InitializeDatabaseAsync();
        var eventData = CreateEventData();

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
        var reference = await db.DivisionHeadReferences.AsNoTracking()
            .SingleAsync(item => item.TenantId == eventData.TenantId
                && item.DivisionHeadId == eventData.DivisionHeadId);
        var inbox = await db.InboxMessages.AsNoTracking()
            .Where(item => item.Id == eventData.EventId)
            .ToListAsync();

        Assert.True(firstResult);
        Assert.False(duplicateResult);
        Assert.Equal(eventData.PersonId, reference.PersonId);
        Assert.Equal(eventData.OccurredAtUtc, reference.SourceOccurredAtUtc);
        Assert.Single(inbox);
    }

    [Fact]
    public async Task SaveAsync_WithDuplicateEventAndDifferentPayload_ShouldNotChangeProjectionOrDuplicateInbox()
    {
        await _factory.InitializeDatabaseAsync();
        var originalEvent = CreateEventData();
        var duplicateEvent = originalEvent with
        {
            PersonId = Guid.NewGuid(),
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
        var reference = await db.DivisionHeadReferences.AsNoTracking()
            .SingleAsync(item => item.TenantId == originalEvent.TenantId
                && item.DivisionHeadId == originalEvent.DivisionHeadId);
        var inbox = await db.InboxMessages.AsNoTracking()
            .Where(item => item.Id == originalEvent.EventId)
            .ToListAsync();

        Assert.Equal(originalEvent.TenantId, reference.TenantId);
        Assert.Equal(originalEvent.DivisionHeadId, reference.DivisionHeadId);
        Assert.Equal(originalEvent.PersonId, reference.PersonId);
        Assert.Equal(originalEvent.OccurredAtUtc, reference.SourceOccurredAtUtc);
        Assert.Single(inbox);
    }

    [Fact]
    public async Task SaveAsync_WithSameDivisionHeadInDifferentTenants_ShouldKeepSeparateProjections()
    {
        await _factory.InitializeDatabaseAsync();
        var divisionHeadId = Guid.NewGuid();
        var firstTenantEvent = CreateEventData(divisionHeadId: divisionHeadId);
        var secondTenantEvent = CreateEventData(divisionHeadId: divisionHeadId);

        using (var scope = _factory.CreateScope())
        {
            var store = GetStore(scope);
            Assert.True(await store.SaveAsync(firstTenantEvent, CancellationToken.None));
            Assert.True(await store.SaveAsync(secondTenantEvent, CancellationToken.None));
        }

        using var verificationScope = _factory.CreateScope();
        var db = verificationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var references = await db.DivisionHeadReferences.AsNoTracking()
            .Where(item => item.DivisionHeadId == divisionHeadId)
            .ToListAsync();

        Assert.Equal(2, references.Count);
        Assert.Contains(references, item => item.TenantId == firstTenantEvent.TenantId
            && item.PersonId == firstTenantEvent.PersonId);
        Assert.Contains(references, item => item.TenantId == secondTenantEvent.TenantId
            && item.PersonId == secondTenantEvent.PersonId);
    }

    [Fact]
    public async Task SaveAsync_WithNewReference_ShouldResolvePendingNotification()
    {
        await _factory.InitializeDatabaseAsync();
        var eventData = CreateEventData();
        var accountUserId = Guid.NewGuid();
        await SavePendingApprovalAsync(eventData.TenantId, eventData.DivisionHeadId);
        await SavePersonAccountReferenceAsync(eventData.TenantId, eventData.PersonId, accountUserId);

        using (var scope = _factory.CreateScope())
        {
            Assert.True(await GetStore(scope).SaveAsync(eventData, CancellationToken.None));
        }

        using var verificationScope = _factory.CreateScope();
        var db = verificationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var notification = await db.NotificationRecords.AsNoTracking()
            .SingleAsync(item => item.TenantId == eventData.TenantId
                && item.DivisionHeadId == eventData.DivisionHeadId);
        var reference = await db.DivisionHeadReferences.AsNoTracking()
            .SingleAsync(item => item.TenantId == eventData.TenantId
                && item.DivisionHeadId == eventData.DivisionHeadId);
        var inbox = await db.InboxMessages.AsNoTracking()
            .SingleAsync(item => item.Id == eventData.EventId);

        Assert.Equal(eventData.PersonId, reference.PersonId);
        Assert.Equal(accountUserId, notification.RecipientUserId);
        Assert.False(notification.IsPending);
        Assert.NotNull(notification.GeneratedAtUtc);
        Assert.NotNull(inbox.ProcessedAtUtc);
    }

    [Fact]
    public async Task SaveAsync_WithDuplicateDifferentPersonPayload_ShouldResolvePendingUsingPersistedPersonId()
    {
        await _factory.InitializeDatabaseAsync();
        var originalEvent = CreateEventData();
        var currentUserId = Guid.NewGuid();
        using (var scope = _factory.CreateScope())
        {
            Assert.True(await GetStore(scope).SaveAsync(originalEvent, CancellationToken.None));
        }

        await SavePendingApprovalAsync(originalEvent.TenantId, originalEvent.DivisionHeadId);
        await SeedActiveAccountAsync(originalEvent, currentUserId);
        var duplicateEvent = originalEvent with
        {
            PersonId = Guid.NewGuid(),
            OccurredAtUtc = Later,
            CorrelationId = Guid.NewGuid()
        };

        using (var duplicateScope = _factory.CreateScope())
        {
            Assert.False(await GetStore(duplicateScope).SaveAsync(duplicateEvent, CancellationToken.None));
        }

        using var verificationScope = _factory.CreateScope();
        var db = verificationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var reference = await db.DivisionHeadReferences.AsNoTracking()
            .SingleAsync(item => item.TenantId == originalEvent.TenantId
                && item.DivisionHeadId == originalEvent.DivisionHeadId);
        var notification = await db.NotificationRecords.AsNoTracking()
            .SingleAsync(item => item.TenantId == originalEvent.TenantId
                && item.DivisionHeadId == originalEvent.DivisionHeadId);
        var inbox = await db.InboxMessages.AsNoTracking()
            .Where(item => item.Id == originalEvent.EventId)
            .ToListAsync();

        Assert.Equal(originalEvent.PersonId, reference.PersonId);
        Assert.Equal(originalEvent.OccurredAtUtc, reference.SourceOccurredAtUtc);
        Assert.Equal(currentUserId, notification.RecipientUserId);
        Assert.False(notification.IsPending);
        Assert.Single(inbox);
    }

    private async Task SavePendingApprovalAsync(Guid tenantId, Guid divisionHeadId)
    {
        using var scope = _factory.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<INotificationStore>();
        Assert.IsType<NotificationStore>(store);
        Assert.True(await store.SaveAsync(CreateApprovalData(tenantId, divisionHeadId), CancellationToken.None));
    }

    private async Task SavePersonAccountReferenceAsync(Guid tenantId, Guid personId, Guid userId)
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
                Earlier,
                AcademicStaffIntegrationEventTypes.PersonAccountLinkedV1,
                "SIA.AcademicStaffService",
                true),
            CancellationToken.None));
    }

    private async Task SeedActiveAccountAsync(DivisionHeadReferenceEventData eventData, Guid userId)
    {
        using var scope = _factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        db.PersonAccountReferences.Add(new PersonAccountReference(
            eventData.TenantId,
            eventData.PersonId,
            userId,
            true,
            Later));
        await db.SaveChangesAsync();
    }

    private static IDivisionHeadReferenceStore GetStore(IServiceScope scope)
    {
        var store = scope.ServiceProvider.GetRequiredService<IDivisionHeadReferenceStore>();
        Assert.IsType<DivisionHeadReferenceStore>(store);
        return store;
    }

    private static DivisionHeadReferenceEventData CreateEventData(
        Guid? tenantId = null,
        Guid? divisionHeadId = null,
        DateTime? occurredAtUtc = null) => new(
        Guid.NewGuid(),
        AcademicStaffIntegrationEventTypes.DivisionHeadCreatedV1,
        "SIA.AcademicStaffService",
        tenantId ?? Guid.NewGuid(),
        Guid.NewGuid(),
        divisionHeadId ?? Guid.NewGuid(),
        Guid.NewGuid(),
        occurredAtUtc ?? Earlier);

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
