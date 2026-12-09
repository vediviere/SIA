extern alias AcademicStaffApi;
extern alias IdentityApi;

using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using SIA.AcademicStaffService.Infrastructure.Persistence.Contexts;
using SIA.BuildingBlocks.Application.Tenancy;
using SIA.BuildingBlocks.Messaging.Outbox;
using SIA.IdentityService.Application.Interfaces.ExternalServices;
using SIA.IdentityService.Infrastructure.ExternalServices;
using SIA.IdentityService.Infrastructure.Persistence.Contexts;
using AcademicStaffProgram = AcademicStaffApi::Program;
using IdentityProgram = IdentityApi::Program;

namespace SIA.StaffAccountLink.IntegrationTests.Infrastructure;

/// <summary>
/// Levanta IdentityService y AcademicStaffService en memoria. El cliente HTTP de Identity llama al AcademicStaff de
/// prueba, así que cada solicitud recorre el flujo real: token, permiso, X-Service-Key, validaciones de ambos
/// servicios, Outbox y respuesta. Bases EF InMemory separadas, una por servicio (cada servicio es dueño de la suya).
/// </summary>
public sealed class StaffLinkEnvironment : IAsyncDisposable
{
    public const string ServiceKey = "clave-servicio-pruebas";
    private const string Issuer = "SIA.IdentityService";
    private const string Audience = "SIA.Platform";

    // Llave exclusiva de pruebas (256 bits); no corresponde a ningún entorno.
    private static readonly string SigningKey = Convert.ToBase64String(Encoding.UTF8.GetBytes("llave-pruebas-integracion-vinculo-staff-0123"));

    private readonly WebApplicationFactory<AcademicStaffProgram> _academicStaff;
    private readonly WebApplicationFactory<IdentityProgram> _identity;

    private StaffLinkEnvironment(bool academicStaffReachable)
    {
        var academicStaffDatabase = Guid.NewGuid().ToString();
        var identityDatabase = Guid.NewGuid().ToString();

        _academicStaff = new WebApplicationFactory<AcademicStaffProgram>().WithWebHostBuilder(builder =>
        {
            ConfigureCommon(builder);
            builder.UseSetting("ServiceAuthentication:IdentityService:Keys:0", ServiceKey);
            builder.ConfigureTestServices(services =>
            {
                ReplaceDatabase<AcademicStaffDbContext>(services, academicStaffDatabase);
                RemoveBackgroundPublishers(services);
            });
        });

        _identity = new WebApplicationFactory<IdentityProgram>().WithWebHostBuilder(builder =>
        {
            ConfigureCommon(builder);
            builder.UseSetting("Token:ExpirationMinutes", "15");
            builder.UseSetting("Token:RefreshTokenExpirationDays", "7");
            builder.UseSetting("Services:TenancyService:BaseUrl", "http://tenancy.test/");
            builder.UseSetting("Services:AcademicStaffService:BaseUrl", "http://academicstaff.test/");
            builder.UseSetting("Services:AcademicStaffService:ServiceKey", ServiceKey);
            builder.ConfigureTestServices(services =>
            {
                ReplaceDatabase<IdentityDbContext>(services, identityDatabase);
                RemoveBackgroundPublishers(services);

                // El cliente tipado de Identity usa el servidor en memoria de AcademicStaff (o uno caído).
                services.AddHttpClient<IAcademicStaffClient, AcademicStaffClient>()
                    .ConfigurePrimaryHttpMessageHandler(() => academicStaffReachable
                        ? _academicStaff.Server.CreateHandler()
                        : new UnreachableHandler());
            });
        });
    }

    public static async Task<StaffLinkEnvironment> StartAsync(bool academicStaffReachable = true)
    {
        var environment = new StaffLinkEnvironment(academicStaffReachable);

        // Fuerza el arranque de ambos hosts y crea las bases con sus datos semilla (roles de Identity).
        using (var scope = environment._identity.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Database.EnsureCreatedAsync();
        }

        _ = environment._academicStaff.Server;

        return await Task.FromResult(environment);
    }

    public HttpClient CreateIdentityClient(string token)
    {
        var client = _identity.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public HttpClient CreateAcademicStaffClient(string token)
    {
        var client = _academicStaff.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public async Task WithIdentityDbAsync(Func<IdentityDbContext, Task> action)
    {
        using var scope = _identity.Services.CreateScope();
        await action(scope.ServiceProvider.GetRequiredService<IdentityDbContext>());
    }

    /// <summary>
    /// Opera sobre la base de AcademicStaff con el tenant indicado (filtro global y guarda de escritura, ADR-03).
    /// </summary>
    public async Task WithAcademicStaffDbAsync(Guid tenantId, Func<AcademicStaffDbContext, Task> action)
    {
        using var scope = _academicStaff.Services.CreateScope();
        using (scope.ServiceProvider.GetRequiredService<TenantScope>().Begin(tenantId))
        {
            await action(scope.ServiceProvider.GetRequiredService<AcademicStaffDbContext>());
        }
    }

    public static string CreateAdministratorToken(Guid tenantId, bool withPermission = true)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString()),
            new("tenant_id", tenantId.ToString()),
            new("role", "Administrator")
        };

        if (withPermission)
        {
            claims.Add(new Claim("permission", "Users.Manage"));
        }

        return CreateToken(claims);
    }

    public static string CreateUserToken(Guid tenantId, Guid userId, string role)
    {
        return CreateToken(
        [
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim("tenant_id", tenantId.ToString()),
            new Claim("role", role)
        ]);
    }

    public async ValueTask DisposeAsync()
    {
        await _identity.DisposeAsync();
        await _academicStaff.DisposeAsync();
    }

    private static string CreateToken(IEnumerable<Claim> claims)
    {
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Convert.FromBase64String(SigningKey)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(Issuer, Audience, claims, expires: DateTime.UtcNow.AddMinutes(10), signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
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
        builder.UseSetting("ConnectionStrings:IdentityDatabase", "no-se-usa");
        builder.UseSetting("ConnectionStrings:AcademicStaffDatabase", "no-se-usa");
    }

    private static void ReplaceDatabase<TContext>(IServiceCollection services, string databaseName)
        where TContext : DbContext
    {
        // EF Core 9+ guarda la configuración de AddDbContext aparte; hay que quitar ambas para cambiar de proveedor.
        services.RemoveAll<DbContextOptions<TContext>>();
        services.RemoveAll<IDbContextOptionsConfiguration<TContext>>();
        services.AddDbContext<TContext>(options => options.UseInMemoryDatabase(databaseName));
    }

    private static void RemoveBackgroundPublishers(IServiceCollection services)
    {
        // Los eventos se verifican en la tabla del Outbox; no se publican a RabbitMQ.
        var publishers = services
            .Where(descriptor => descriptor.ServiceType == typeof(IHostedService) && descriptor.ImplementationType == typeof(OutboxPublisherService))
            .ToList();

        foreach (var descriptor in publishers)
        {
            services.Remove(descriptor);
        }

        services.RemoveMassTransitHostedService();
    }

    /// <summary>
    /// Simula AcademicStaffService inalcanzable (PLAN-11, criterio 10).
    /// </summary>
    private sealed class UnreachableHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            throw new HttpRequestException("Conexión rechazada (simulada).", null, null);
        }
    }
}
