using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SIA.DocumentsService.Infrastructure.Persistence.Contexts;

namespace SIA.DocumentsService.Tests.Api;

/// <summary>
/// El servicio arranca con su propia configuración y el health check consulta su base.
/// </summary>
public sealed class HealthEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public HealthEndpointTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Health_WhenDatabaseIsReachable_ShouldReturnHealthyWithoutToken()
    {
        var client = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Token:Issuer", "test-issuer");
            builder.UseSetting("Token:Audience", "test-audience");
            builder.UseSetting("Token:SigningKey", Convert.ToBase64String(Encoding.UTF8.GetBytes("llave-de-prueba-documents-1234567890")));
            builder.UseSetting("RabbitMq:Username", "test");
            builder.UseSetting("RabbitMq:Password", "test");

            builder.ConfigureTestServices(services =>
            {
                // EF Core 9+ guarda la configuración de AddDbContext aparte; hay que quitar ambas para cambiar de proveedor.
                services.RemoveAll<DbContextOptions<DocumentsDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<DocumentsDbContext>>();
                services.AddDbContext<DocumentsDbContext>(options => options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
            });
        }).CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("SIA.DocumentsService.Api", body.RootElement.GetProperty("service").GetString());
        Assert.Equal("Healthy", body.RootElement.GetProperty("status").GetString());
    }
}
