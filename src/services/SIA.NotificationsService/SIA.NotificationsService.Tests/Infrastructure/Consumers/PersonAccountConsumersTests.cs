using System.Reflection;
using MassTransit;
using SIA.AcademicStaffService.Contracts.IntegrationEvents.Persons;
using SIA.NotificationsService.Application.Interfaces.DataStores;
using SIA.NotificationsService.Application.Models.Notifications;
using SIA.NotificationsService.Infrastructure.MessageBus.Consumers;

namespace SIA.NotificationsService.Tests.Infrastructure.Consumers;

public sealed class PersonAccountConsumersTests
{
    private static readonly DateTime OccurredAtUtc = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task PersonAccountLinkedConsumer_ShouldMapEventAndPassCancellationToken()
    {
        var integrationEvent = CreateLinkedEvent();
        using var cancellationSource = new CancellationTokenSource();
        var store = new CapturingPersonAccountReferenceStore();
        var consumer = new PersonAccountLinkedConsumer(store);
        var context = CreateContext(integrationEvent, cancellationSource.Token);

        await consumer.Consume(context);

        Assert.Equal(
            new PersonAccountReferenceEventData(
                integrationEvent.EventId,
                integrationEvent.CorrelationId,
                integrationEvent.TenantId,
                integrationEvent.PersonId,
                integrationEvent.UserId,
                integrationEvent.OccurredAtUtc,
                "PersonAccountLinkedIntegrationEvent.v1",
                "SIA.AcademicStaffService",
                true),
            store.EventData);
        Assert.Equal(cancellationSource.Token, store.CancellationToken);
        Assert.Equal(1, store.CallCount);
    }

    [Fact]
    public async Task PersonAccountUnlinkedConsumer_ShouldMapEventAndPassCancellationToken()
    {
        var integrationEvent = CreateUnlinkedEvent();
        using var cancellationSource = new CancellationTokenSource();
        var store = new CapturingPersonAccountReferenceStore();
        var consumer = new PersonAccountUnlinkedConsumer(store);
        var context = CreateContext(integrationEvent, cancellationSource.Token);

        await consumer.Consume(context);

        Assert.Equal(
            new PersonAccountReferenceEventData(
                integrationEvent.EventId,
                integrationEvent.CorrelationId,
                integrationEvent.TenantId,
                integrationEvent.PersonId,
                integrationEvent.UserId,
                integrationEvent.OccurredAtUtc,
                "PersonAccountUnlinkedIntegrationEvent.v1",
                "SIA.AcademicStaffService",
                false),
            store.EventData);
        Assert.Equal(cancellationSource.Token, store.CancellationToken);
        Assert.Equal(1, store.CallCount);
    }

    private static PersonAccountLinkedIntegrationEvent CreateLinkedEvent() => new()
    {
        EventId = Guid.NewGuid(),
        CorrelationId = Guid.NewGuid(),
        OccurredAtUtc = OccurredAtUtc,
        TenantId = Guid.NewGuid(),
        PersonId = Guid.NewGuid(),
        UserId = Guid.NewGuid(),
        LinkedByUserId = Guid.NewGuid()
    };

    private static PersonAccountUnlinkedIntegrationEvent CreateUnlinkedEvent() => new()
    {
        EventId = Guid.NewGuid(),
        CorrelationId = Guid.NewGuid(),
        OccurredAtUtc = OccurredAtUtc,
        TenantId = Guid.NewGuid(),
        PersonId = Guid.NewGuid(),
        UserId = Guid.NewGuid(),
        UnlinkedByUserId = Guid.NewGuid()
    };

    private static ConsumeContext<TMessage> CreateContext<TMessage>(
        TMessage message,
        CancellationToken cancellationToken)
        where TMessage : class
    {
        var context = DispatchProxy.Create<ConsumeContext<TMessage>, ConsumeContextProxy<TMessage>>();
        ((ConsumeContextProxy<TMessage>)(object)context).Initialize(message, cancellationToken);
        return context;
    }

    private sealed class CapturingPersonAccountReferenceStore : IPersonAccountReferenceStore
    {
        public PersonAccountReferenceEventData? EventData { get; private set; }
        public CancellationToken CancellationToken { get; private set; }
        public int CallCount { get; private set; }

        public Task<bool> SaveAsync(
            PersonAccountReferenceEventData eventData,
            CancellationToken cancellationToken)
        {
            EventData = eventData;
            CancellationToken = cancellationToken;
            CallCount++;
            return Task.FromResult(true);
        }
    }

    public class ConsumeContextProxy<TMessage> : DispatchProxy
        where TMessage : class
    {
        private TMessage? _message;
        private CancellationToken _cancellationToken;

        public void Initialize(TMessage message, CancellationToken cancellationToken)
        {
            _message = message;
            _cancellationToken = cancellationToken;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
            targetMethod?.Name switch
            {
                "get_Message" => _message,
                "get_CancellationToken" => _cancellationToken,
                _ => throw new NotSupportedException(
                    $"Unexpected ConsumeContext member: {targetMethod?.Name}")
            };
    }
}
