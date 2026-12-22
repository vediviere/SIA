using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using SIA.NotificationsService.Infrastructure.MessageBus.Consumers;

namespace SIA.NotificationsService.IntegrationTests.Infrastructure;

public sealed class NotificationsMassTransitHarnessTests : IClassFixture<NotificationsApiFactory>
{
    private readonly NotificationsApiFactory _factory;

    public NotificationsMassTransitHarnessTests(NotificationsApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Factory_UsesInMemoryTransportAndRetainsAllRegisteredConsumers()
    {
        await _factory.InitializeDatabaseAsync();

        var harness = _factory.Services.GetRequiredService<ITestHarness>();

        var busControl = _factory.Services.GetRequiredService<IBusControl>();
        Assert.Equal("loopback", busControl.Address.Scheme);
        Assert.NotNull(harness.GetConsumerHarness<AcademicLoadApprovedConsumer>());
        Assert.NotNull(harness.GetConsumerHarness<DivisionHeadCreatedConsumer>());
        Assert.NotNull(harness.GetConsumerHarness<PersonAccountLinkedConsumer>());
        Assert.NotNull(harness.GetConsumerHarness<PersonAccountUnlinkedConsumer>());
    }
}
