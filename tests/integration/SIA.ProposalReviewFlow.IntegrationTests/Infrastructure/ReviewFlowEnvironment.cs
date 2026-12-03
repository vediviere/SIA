extern alias AdminBffApi;
extern alias SchedulingApi;
extern alias WorkflowApi;

using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using SIA.BuildingBlocks.Messaging.Outbox;
using SIA.SchedulingService.Infrastructure.Persistence.Contexts;
using SIA.WorkflowService.Infrastructure.Persistence.Contexts;
using AdminBffProgram = AdminBffApi::Program;
using ISchedulingClient = AdminBffApi::SIA.AdminBff.Clients.Scheduling.Clients.ISchedulingClient;
using IWorkflowClient = AdminBffApi::SIA.AdminBff.Clients.Workflow.IWorkflowClient;
using SchedulingClient = AdminBffApi::SIA.AdminBff.Clients.Scheduling.Clients.SchedulingClient;
using SchedulingProgram = SchedulingApi::Program;
using WorkflowClient = AdminBffApi::SIA.AdminBff.Clients.Workflow.WorkflowClient;
using WorkflowProgram = WorkflowApi::Program;

namespace SIA.ProposalReviewFlow.IntegrationTests.Infrastructure;

/// <summary>
/// Levanta AdminBff, SchedulingService y WorkflowService en memoria (PLAN-07, SIA-154). AdminBff llama a los dos
/// servicios de prueba por HTTP con el token del usuario, y cada servicio tiene su propia base en memoria (cada
/// servicio es dueño de la suya): Workflow en SQLite, que aplica su índice único por versión; Scheduling en EF
/// InMemory, porque su configuración usa nvarchar(max), que SQLite no acepta. Los eventos viajan como en producción: se guardan en el Outbox del servicio
/// que los emite y <see cref="RelayAsync{TEvent}"/> los entrega al bus en memoria del servicio que los consume, donde
/// corre el consumidor real; <see cref="DeliveryTracker"/> confirma que cada consumo terminó. Así cada paso del flujo
/// es explícito y no depende de tiempos de sondeo.
/// </summary>
public sealed class ReviewFlowEnvironment : IAsyncDisposable
{
    private const string Issuer = "SIA.IdentityService";
    private const string Audience = "SIA.Platform";

    // Llave exclusiva de pruebas (256 bits); no corresponde a ningún entorno.
    private static readonly string SigningKey = Convert.ToBase64String(Encoding.UTF8.GetBytes("llave-pruebas-integracion-flujo-revision-01"));

    private readonly string _schedulingDatabase = Guid.NewGuid().ToString();
    private readonly SqliteConnection _workflowConnection = new("Data Source=:memory:");
    private readonly WebApplicationFactory<SchedulingProgram> _scheduling;
    private readonly WebApplicationFactory<WorkflowProgram> _workflow;
    private readonly WebApplicationFactory<AdminBffProgram> _adminBff;
    private readonly DeliveryTracker _schedulingTracker = new();
    private readonly DeliveryTracker _workflowTracker = new();

    private ReviewFlowEnvironment()
    {
        _workflowConnection.Open();

        _scheduling = new WebApplicationFactory<SchedulingProgram>().WithWebHostBuilder(builder =>
        {
            ConfigureCommon(builder);
            builder.UseSetting("ConnectionStrings:SchedulingDatabase", "no-se-usa");
            builder.UseSetting("Services:AcademicStaffService", "http://academicstaff.test/");
            builder.ConfigureTestServices(services =>
            {
                ReplaceDatabase<SchedulingDbContext>(services, options => options.UseInMemoryDatabase(_schedulingDatabase));
                UseInMemoryBus(services);

                // TEMPORAL: AcademicLoadGroupsController declara la ruta "api/[AcademicLoadGroups]", que ASP.NET no
                // resuelve, y SchedulingService no arranca. No forma parte de este flujo; se excluye solo aquí hasta
                // que se corrija en su propio bugfix. Al corregirse, quitar esta línea y ExcludedControllerProvider.
                services.AddControllers().ConfigureApplicationPartManager(manager =>
                    manager.FeatureProviders.Add(new ExcludedControllerProvider("AcademicLoadGroupsController")));
            });
        });

        _workflow = new WebApplicationFactory<WorkflowProgram>().WithWebHostBuilder(builder =>
        {
            ConfigureCommon(builder);
            builder.UseSetting("ConnectionStrings:WorkflowDatabase", "no-se-usa");
            builder.ConfigureTestServices(services =>
            {
                ReplaceDatabase<WorkflowDbContext>(services, options => options.UseSqlite(_workflowConnection));
                UseInMemoryBus(services);
            });
        });

        _adminBff = new WebApplicationFactory<AdminBffProgram>().WithWebHostBuilder(builder =>
        {
            ConfigureCommon(builder);
            builder.UseSetting("Services:AcademicService:BaseUrl", "http://academic.test/");
            builder.UseSetting("Services:SchedulingService:BaseUrl", "http://scheduling.test/");
            builder.UseSetting("Services:WorkflowService:BaseUrl", "http://workflow.test/");
            builder.ConfigureTestServices(services =>
            {
                // Los clientes tipados de AdminBff llegan a los servidores en memoria de cada servicio.
                services.AddHttpClient<ISchedulingClient, SchedulingClient>()
                    .ConfigurePrimaryHttpMessageHandler(() => _scheduling.Server.CreateHandler());
                services.AddHttpClient<IWorkflowClient, WorkflowClient>()
                    .ConfigurePrimaryHttpMessageHandler(() => _workflow.Server.CreateHandler());
            });
        });
    }

    public static async Task<ReviewFlowEnvironment> StartAsync()
    {
        var environment = new ReviewFlowEnvironment();

        using (var scope = environment._scheduling.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<SchedulingDbContext>().Database.EnsureCreatedAsync();
        }

        using (var scope = environment._workflow.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<WorkflowDbContext>().Database.EnsureCreatedAsync();
        }

        _ = environment._adminBff.Server;

        environment._scheduling.Services.GetRequiredService<IBus>().ConnectConsumeObserver(environment._schedulingTracker);
        environment._workflow.Services.GetRequiredService<IBus>().ConnectConsumeObserver(environment._workflowTracker);

        return environment;
    }

    public HttpClient CreateAdminBffClient(string? token)
    {
        return WithToken(_adminBff.CreateClient(), token);
    }

    public HttpClient CreateSchedulingClient(string? token)
    {
        return WithToken(_scheduling.CreateClient(), token);
    }

    public HttpClient CreateWorkflowClient(string? token)
    {
        return WithToken(_workflow.CreateClient(), token);
    }

    public async Task<T> WithSchedulingDbAsync<T>(Func<SchedulingDbContext, Task<T>> query)
    {
        using var scope = _scheduling.Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<SchedulingDbContext>());
    }

    public async Task<T> WithWorkflowDbAsync<T>(Func<WorkflowDbContext, Task<T>> query)
    {
        using var scope = _workflow.Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<WorkflowDbContext>());
    }

    /// <summary>
    /// Entrega al servicio destino los eventos <typeparamref name="TEvent"/> pendientes en el Outbox del servicio
    /// origen, espera a que el consumidor real termine y los marca como procesados, igual que el publicador del Outbox.
    /// Devuelve los eventos entregados para poder repetirlos (entrega duplicada).
    /// </summary>
    public async Task<IReadOnlyList<TEvent>> RelayAsync<TEvent>(Service from, Service to)
        where TEvent : class
    {
        using var scope = Services(from).CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IOutboxStore>();
        var registry = scope.ServiceProvider.GetRequiredService<OutboxEventRegistry>();
        var pending = await store.GetPendingAsync(DateTime.UtcNow, 100, CancellationToken.None);
        var delivered = new List<TEvent>();

        foreach (var message in pending.Where(message => registry.Resolve(message.EventType) == typeof(TEvent)))
        {
            var integrationEvent = (TEvent)(JsonSerializer.Deserialize(message.Payload, typeof(TEvent))
                ?? throw new InvalidOperationException($"No fue posible deserializar {message.EventType}."));

            await DeliverAsync(integrationEvent, to);

            message.MarkAsProcessed();
            delivered.Add(integrationEvent);
        }

        await store.SaveChangesAsync(CancellationToken.None);

        return delivered;
    }

    /// <summary>
    /// Publica un evento en el bus del servicio destino y espera a que su consumidor lo procese; falla si el
    /// consumidor lanzó una excepción. Sirve también para simular una entrega duplicada de RabbitMQ.
    /// </summary>
    public async Task DeliverAsync<TEvent>(TEvent integrationEvent, Service to)
        where TEvent : class
    {
        var bus = Services(to).GetRequiredService<IBus>();
        var messageId = NewId.NextGuid();

        await Tracker(to).WaitAsync(
            messageId,
            () => bus.Publish(integrationEvent, context => context.MessageId = messageId),
            $"{typeof(TEvent).Name} en {to}");
    }

    public static string CreateToken(Guid tenantId, Guid userId, string role)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim("tenant_id", tenantId.ToString()),
            new Claim("role", role)
        };

        var credentials = new SigningCredentials(new SymmetricSecurityKey(Convert.FromBase64String(SigningKey)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(Issuer, Audience, claims, expires: DateTime.UtcNow.AddMinutes(10), signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public async ValueTask DisposeAsync()
    {
        await _adminBff.DisposeAsync();
        await _workflow.DisposeAsync();
        await _scheduling.DisposeAsync();
        await _workflowConnection.DisposeAsync();
    }

    private IServiceProvider Services(Service service) => service switch
    {
        Service.Scheduling => _scheduling.Services,
        Service.Workflow => _workflow.Services,
        _ => throw new ArgumentOutOfRangeException(nameof(service), service, null)
    };

    private DeliveryTracker Tracker(Service service) => service == Service.Scheduling ? _schedulingTracker : _workflowTracker;

    private static HttpClient WithToken(HttpClient client, string? token)
    {
        if (token is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return client;
    }

    private static void ConfigureCommon(IWebHostBuilder builder)
    {
        // "Testing" no carga User Secrets; UseSetting llega antes de que Program.cs lea la configuración.
        builder.UseEnvironment("Testing");
        builder.UseSetting("Token:Issuer", Issuer);
        builder.UseSetting("Token:Audience", Audience);
        builder.UseSetting("Token:SigningKey", SigningKey);
        builder.UseSetting("RabbitMq:Host", "localhost");
        builder.UseSetting("RabbitMq:VirtualHost", "/");
        builder.UseSetting("RabbitMq:Username", "test");
        builder.UseSetting("RabbitMq:Password", "test");
    }

    private static void ReplaceDatabase<TContext>(IServiceCollection services, Action<DbContextOptionsBuilder> configure)
        where TContext : DbContext
    {
        // EF Core 9+ guarda la configuración de AddDbContext aparte; hay que quitar ambas para cambiar de proveedor.
        services.RemoveAll<DbContextOptions<TContext>>();
        services.RemoveAll<IDbContextOptionsConfiguration<TContext>>();
        services.AddDbContext<TContext>(configure);
    }

    private static void UseInMemoryBus(IServiceCollection services)
    {
        // El publicador del Outbox en segundo plano se sustituye por RelayAsync; RabbitMQ, por el bus en memoria
        // de MassTransit, que conserva los consumidores registrados por el servicio.
        var publishers = services
            .Where(descriptor => descriptor.ServiceType == typeof(IHostedService) && descriptor.ImplementationType == typeof(OutboxPublisherService))
            .ToList();

        foreach (var descriptor in publishers)
        {
            services.Remove(descriptor);
        }

        services.AddMassTransitTestHarness();
    }
}

public enum Service
{
    Scheduling,
    Workflow
}
