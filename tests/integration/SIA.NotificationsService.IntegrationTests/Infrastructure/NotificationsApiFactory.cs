using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using SIA.NotificationsService.Infrastructure.Persistence;

namespace SIA.NotificationsService.IntegrationTests.Infrastructure;

public sealed class NotificationsApiFactory : WebApplicationFactory<Program>
{
    private const string SqlServerDatabaseName = "SIA_Notifications_IntegrationTests";

    private readonly SqliteConnection? _connection;
    private readonly string? _sqlServerConnectionString;

    public NotificationsApiFactory()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets(typeof(NotificationsApiFactory).Assembly, optional: true)
            .AddEnvironmentVariables()
            .Build();

        var configuredConnectionString = configuration[
            "ConnectionStrings:NotificationsDatabase"];

        if (string.IsNullOrWhiteSpace(configuredConnectionString))
        {
            _connection = new SqliteConnection("Data Source=:memory:");
            _connection.Open();
            return;
        }

        var sqlConnectionString = new SqlConnectionStringBuilder(configuredConnectionString);
        if (!string.Equals(
                sqlConnectionString.InitialCatalog,
                SqlServerDatabaseName,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"La conexión SQL Server de Integration Tests debe apuntar exclusivamente a " +
                $"'{SqlServerDatabaseName}'. Base configurada: '{sqlConnectionString.InitialCatalog}'.");
        }

        _sqlServerConnectionString = configuredConnectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureLogging(logging =>
        {
            logging.ClearProviders();
            logging.AddConsole();
        });

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:NotificationsDatabase"] = _sqlServerConnectionString ?? "not-used-by-tests",
                ["RabbitMq:Host"] = "localhost",
                ["RabbitMq:VirtualHost"] = "/",
                ["RabbitMq:Username"] = "test",
                ["RabbitMq:Password"] = "test"
            });
        });

        builder.ConfigureTestServices(services =>
        {
            ReplaceDatabase(services);

            // Replaces the production RabbitMQ bus registration with MassTransit 8.5.10's
            // in-memory test harness while retaining the consumers registered by Program.
            services.AddMassTransitTestHarness();
        });
    }

    public IServiceScope CreateScope() => Services.CreateScope();

    public async Task InitializeDatabaseAsync()
    {
        using var scope = CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        if (_sqlServerConnectionString is not null)
        {
            await dbContext.Database.MigrateAsync();
        }
        else
        {
            await dbContext.Database.EnsureCreatedAsync();
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _connection?.Dispose();
        }
    }

    private void ReplaceDatabase(IServiceCollection services)
    {
        services.RemoveAll<DbContextOptions<NotificationsDbContext>>();
        services.RemoveAll<IDbContextOptionsConfiguration<NotificationsDbContext>>();
        if (_sqlServerConnectionString is not null)
        {
            services.AddDbContext<NotificationsDbContext>(options =>
                options.UseSqlServer(_sqlServerConnectionString));
            return;
        }

        services.AddDbContext<NotificationsDbContext>(options => options.UseSqlite(_connection!));
    }
}
