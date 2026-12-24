using MassTransit;
using MassTransit.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;
using SIA.NotificationsService.Application.Interfaces.DataStores;
using SIA.NotificationsService.Application.Models.Notifications;
using SIA.NotificationsService.Domain.References;
using SIA.NotificationsService.Infrastructure.MessageBus.Consumers;
using SIA.NotificationsService.Infrastructure.Persistence;
using SIA.NotificationsService.Infrastructure.Persistence.DataStores;
using SIA.SchedulingService.Contracts.IntegrationEvents;
using SIA.SchedulingService.Contracts.IntegrationEvents.AcademicLoadProposal;

namespace SIA.NotificationsService.Tests.Infrastructure.Consumers;

public sealed class AcademicLoadApprovedConsumerTests
{
    [Fact]
    public async Task Consume_WithApprovedAcademicLoad_ShouldPersistNotificationAndInbox()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<NotificationsDbContext>(options => options.UseSqlite(connection));
        services.AddScoped<INotificationStore, NotificationStore>();
        services.AddMassTransitTestHarness(configurator =>
        {
            configurator.AddConsumer<AcademicLoadApprovedConsumer>();
        });

        await using var provider = services.BuildServiceProvider(true);
        using (var setupScope = provider.CreateScope())
        {
            var dbContext = setupScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
            await dbContext.Database.EnsureCreatedAsync();
        }

        var integrationEvent = CreateEvent();
        var personId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        using (var setupScope = provider.CreateScope())
        {
            var dbContext = setupScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
            dbContext.DivisionHeadReferences.Add(new DivisionHeadReference(
                integrationEvent.TenantId,
                integrationEvent.DivisionHeadId,
                personId,
                integrationEvent.OccurredAtUtc));
            dbContext.PersonAccountReferences.Add(new PersonAccountReference(
                integrationEvent.TenantId,
                personId,
                userId,
                true,
                integrationEvent.OccurredAtUtc));
            await dbContext.SaveChangesAsync();
        }

        var harness = await provider.StartTestHarness();
        var generationStartedAtUtc = DateTime.UtcNow;

        await harness.Bus.Publish(integrationEvent);

        var consumerHarness = harness.GetConsumerHarness<AcademicLoadApprovedConsumer>();
        Assert.True(await harness.Consumed.Any<AcademicLoadApprovedIntegrationEvent>());
        Assert.True(await consumerHarness.Consumed.Any<AcademicLoadApprovedIntegrationEvent>());

        using var verificationScope = provider.CreateScope();
        var verificationContext = verificationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var notification = Assert.Single(await verificationContext.NotificationRecords.AsNoTracking().ToListAsync());
        var inbox = Assert.Single(await verificationContext.InboxMessages.AsNoTracking().ToListAsync());

        Assert.Equal(integrationEvent.EventId, notification.SourceEventId);
        Assert.Equal(integrationEvent.EventId, inbox.Id);
        Assert.Equal(SchedulingIntegrationEventTypes.AcademicLoadApprovedV1, notification.SourceEventType);
        Assert.Equal(SchedulingIntegrationEventTypes.AcademicLoadApprovedV1, inbox.EventType);
        Assert.Equal("SIA.SchedulingService", inbox.SourceService);
        Assert.Equal(integrationEvent.TenantId, notification.TenantId);
        Assert.Equal(integrationEvent.TenantId, inbox.TenantId);
        Assert.Equal(integrationEvent.CorrelationId, notification.CorrelationId);
        Assert.Equal(integrationEvent.CorrelationId, inbox.CorrelationId);
        Assert.Equal(integrationEvent.OccurredAtUtc, notification.OccurredAtUtc);
        Assert.Equal(integrationEvent.ProposalId, notification.ProposalId);
        Assert.Equal(integrationEvent.EducationalProgramId, notification.EducationalProgramId);
        Assert.Equal(integrationEvent.AcademicPeriodId, notification.AcademicPeriodId);
        Assert.Equal(integrationEvent.DivisionHeadId, notification.DivisionHeadId);
        Assert.Equal(integrationEvent.Version, notification.Version);
        Assert.Equal(userId, notification.RecipientUserId);
        Assert.Equal(
            "La carga académica fue aprobada. Las cargas están disponibles para iniciar la generación de horarios.",
            notification.Message);
        Assert.False(notification.IsPending);
        Assert.InRange(notification.GeneratedAtUtc!.Value, generationStartedAtUtc, DateTime.UtcNow);
        Assert.NotNull(inbox.ProcessedAtUtc);
        Assert.Equal(0, inbox.RetryCount);
        Assert.Null(inbox.Error);
    }

    [Fact]
    public async Task Consume_WithDuplicateEventId_ShouldPersistOnlyOneNotificationAndInbox()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<NotificationsDbContext>(options => options.UseSqlite(connection));
        services.AddScoped<INotificationStore, NotificationStore>();
        services.AddMassTransitTestHarness(configurator =>
        {
            configurator.AddConsumer<AcademicLoadApprovedConsumer>();
        });

        await using var provider = services.BuildServiceProvider(true);
        using (var setupScope = provider.CreateScope())
        {
            var dbContext = setupScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
            await dbContext.Database.EnsureCreatedAsync();
        }

        var harness = await provider.StartTestHarness();
        var integrationEvent = CreateEvent();
        var consumerHarness = harness.GetConsumerHarness<AcademicLoadApprovedConsumer>();

        await harness.Bus.Publish(integrationEvent);
        Assert.True(await consumerHarness.Consumed.Any<AcademicLoadApprovedIntegrationEvent>(x =>
            x.Context.Message.EventId == integrationEvent.EventId));

        await harness.Bus.Publish(integrationEvent);
        var matchingDeliveries = consumerHarness.Consumed
            .SelectAsync<AcademicLoadApprovedIntegrationEvent>(x => x.Context.Message.EventId == integrationEvent.EventId);
        var consumedDeliveries = new List<IReceivedMessage<AcademicLoadApprovedIntegrationEvent>>();
        await foreach (var delivery in matchingDeliveries)
        {
            consumedDeliveries.Add(delivery);
            if (consumedDeliveries.Count == 2)
            {
                break;
            }
        }
        Assert.Equal(2, consumedDeliveries.Count);

        using var verificationScope = provider.CreateScope();
        var verificationContext = verificationScope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var notification = Assert.Single(await verificationContext.NotificationRecords
            .Where(x => x.SourceEventId == integrationEvent.EventId)
            .ToListAsync());
        Assert.Equal(1, await verificationContext.InboxMessages
            .CountAsync(x => x.Id == integrationEvent.EventId));
        Assert.True(notification.IsPending);
        Assert.Null(notification.RecipientUserId);
        Assert.Null(notification.GeneratedAtUtc);
    }

    [Fact]
    public async Task Consume_ShouldPassContextCancellationTokenToStore()
    {
        using var cancellationSource = new CancellationTokenSource();
        var store = new CapturingNotificationStore();
        var consumer = new AcademicLoadApprovedConsumer(store);
        var context = DispatchProxy.Create<ConsumeContext<AcademicLoadApprovedIntegrationEvent>, ConsumeContextProxy>();
        ((ConsumeContextProxy)(object)context).Initialize(CreateEvent(), cancellationSource.Token);

        await consumer.Consume(context);

        Assert.Equal(cancellationSource.Token, store.CancellationToken);
        Assert.NotNull(store.EventData);
    }

    private static AcademicLoadApprovedIntegrationEvent CreateEvent() => new()
    {
        EventId = Guid.NewGuid(),
        CorrelationId = Guid.NewGuid(),
        OccurredAtUtc = new DateTime(2026, 11, 29, 18, 42, 15, DateTimeKind.Utc),
        TenantId = Guid.NewGuid(),
        ProposalId = Guid.NewGuid(),
        EducationalProgramId = Guid.NewGuid(),
        AcademicPeriodId = Guid.NewGuid(),
        DivisionHeadId = Guid.NewGuid(),
        Version = 1
    };

    private sealed class CapturingNotificationStore : INotificationStore
    {
        public NotificationEventData? EventData { get; private set; }
        public CancellationToken CancellationToken { get; private set; }

        public Task<bool> WasProcessedAsync(Guid eventId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> SaveAsync(NotificationEventData eventData, CancellationToken cancellationToken)
        {
            EventData = eventData;
            CancellationToken = cancellationToken;
            return Task.FromResult(true);
        }

        public Task ResolvePendingForDivisionHeadAsync(
            Guid tenantId,
            Guid divisionHeadId,
            Guid personId,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task ResolvePendingForPersonAsync(
            Guid tenantId,
            Guid personId,
            Guid userId,
            bool isActive,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    public class ConsumeContextProxy : DispatchProxy
    {
        private AcademicLoadApprovedIntegrationEvent? _message;
        private CancellationToken _cancellationToken;

        public void Initialize(AcademicLoadApprovedIntegrationEvent message, CancellationToken cancellationToken)
        {
            _message = message;
            _cancellationToken = cancellationToken;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            return targetMethod?.Name switch
            {
                "get_Message" => _message,
                "get_CancellationToken" => _cancellationToken,
                _ => throw new NotSupportedException($"Unexpected ConsumeContext member: {targetMethod?.Name}")
            };
        }
    }
}
