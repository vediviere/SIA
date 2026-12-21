using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.VisualStudio.TestPlatform.TestHost;
using SIA.AcademicService.Infrastructure.Persistence.Contexts;
using SIA.BuildingBlocks.Messaging.Outbox;

namespace SIA.AcademicService.IntegrationTests.Infrastructure;

public sealed class AcademicApiFactory : WebApplicationFactory<Program>
{
    public const string TestSigningKey = "MDEyMzQ1Njc4OUFCQ0RFRjAxMjM0NTY3ODlBQkNERUY=";
    public const string TestIssuer = "SIA.IdentityService";
    public const string TestAudience = "SIA.Platform";

    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Token:Issuer"] = TestIssuer,
                ["Token:Audience"] = TestAudience,
                ["Token:SigningKey"] = TestSigningKey
            });
        });

        builder.ConfigureServices(services =>
        {
            ReplaceDatabase(services);
            RemoveExternalHostedServices(services);
        });
    }

    private void ReplaceDatabase(IServiceCollection services)
    {
        services.RemoveAll<DbContextOptions<AcademicDbContext>>();
        services.RemoveAll<IDbContextOptionsConfiguration<AcademicDbContext>>();

        if (_connection.State != System.Data.ConnectionState.Open)
        {
            _connection.Open();
        }

        services.AddDbContext<AcademicDbContext>(options =>
        {
            options.UseSqlite(_connection);
        });
    }

    private static void RemoveExternalHostedServices(IServiceCollection services)
    {
        var descriptors = services
            .Where(descriptor =>
                descriptor.ServiceType == typeof(IHostedService) &&
                descriptor.ImplementationType == typeof(OutboxPublisherService))
            .ToList();

        foreach (var descriptor in descriptors)
        {
            services.Remove(descriptor);
        }

        services.RemoveMassTransitHostedService();
    }

    public async Task InitializeDatabaseAsync()
    {
        using var scope = CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
    }

    public IServiceScope CreateScope() => Services.CreateScope();

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
