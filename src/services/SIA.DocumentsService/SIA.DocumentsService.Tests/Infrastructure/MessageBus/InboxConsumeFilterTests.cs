using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using SIA.BuildingBlocks.Messaging.Inbox;
using SIA.DocumentsService.Tests.Common.Fakes;

namespace SIA.DocumentsService.Tests.Infrastructure.MessageBus;

/// <summary>
/// La base de consumo de eventos de DocumentsService (mismo patrón que ReportingService): el Inbox registra
/// cada evento con su TenantId y CorrelationId y evita procesarlo dos veces.
/// </summary>
public sealed class InboxConsumeFilterTests
{
    [Fact]
    public async Task Publish_WithNewMessage_ShouldProcessAndRecordTenantAndCorrelation()
    {
        var inboxStore = new FakeInboxStore();
        var tracker = new ExecutionTracker();
        var tenantId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();
        await using var provider = CreateServiceProvider(inboxStore, tracker);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await harness.Bus.Publish(new SampleIntegrationEvent(tenantId, correlationId), context => context.MessageId = Guid.NewGuid());

        Assert.True(await harness.Consumed.Any<SampleIntegrationEvent>());
        Assert.Equal(1, tracker.Count);
        Assert.NotNull(inboxStore.AddedMessage);
        Assert.True(inboxStore.AddedMessage.IsProcessed);
        Assert.Equal(tenantId, inboxStore.AddedMessage.TenantId);
        Assert.Equal(correlationId, inboxStore.AddedMessage.CorrelationId);
    }

    [Fact]
    public async Task Publish_SameMessageTwice_ShouldProcessOnlyOnce()
    {
        var inboxStore = new FakeInboxStore();
        var tracker = new ExecutionTracker();
        var messageId = Guid.NewGuid();
        var message = new SampleIntegrationEvent(Guid.NewGuid(), Guid.NewGuid());
        await using var provider = CreateServiceProvider(inboxStore, tracker);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await harness.Bus.Publish(message, context => context.MessageId = messageId);
        Assert.True(await harness.Consumed.Any<SampleIntegrationEvent>());

        await harness.Bus.Publish(message, context => context.MessageId = messageId);
        await harness.InactivityTask;

        Assert.Equal(1, tracker.Count);
    }

    private static ServiceProvider CreateServiceProvider(FakeInboxStore inboxStore, ExecutionTracker tracker)
    {
        return new ServiceCollection()
            .AddLogging()
            .AddSingleton<IInboxStore>(inboxStore)
            .AddSingleton(tracker)
            .AddMassTransitTestHarness(configurator =>
            {
                configurator.AddConsumer<SampleConsumer>();
                configurator.UsingInMemory((context, bus) =>
                {
                    bus.UseConsumeFilter(typeof(InboxConsumeFilter<>), context);
                    bus.ConfigureEndpoints(context);
                });
            })
            .BuildServiceProvider(true);
    }

    private sealed record SampleIntegrationEvent(Guid TenantId, Guid CorrelationId);

    private sealed class ExecutionTracker
    {
        public int Count { get; private set; }

        public void Increment() => Count++;
    }

    private sealed class SampleConsumer(ExecutionTracker tracker) : IConsumer<SampleIntegrationEvent>
    {
        public Task Consume(ConsumeContext<SampleIntegrationEvent> context)
        {
            tracker.Increment();
            return Task.CompletedTask;
        }
    }
}
