using System.Net;
using SIA.NotificationsService.IntegrationTests.Infrastructure;

namespace SIA.NotificationsService.IntegrationTests;

public sealed class HealthEndpointTests : IClassFixture<NotificationsApiFactory>
{
    private readonly NotificationsApiFactory _factory;

    public HealthEndpointTests(NotificationsApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetHealth_WhenHostStarts_ShouldReturnOkWithoutExternalInfrastructure()
    {
        await _factory.InitializeDatabaseAsync();
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
