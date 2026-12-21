using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIA.AcademicService.Contracts.Requests.ServiceComplementaries;
using SIA.AcademicService.Contracts.Responses.ServiceComplementaries;
using SIA.AcademicService.Domain.Entities;
using SIA.AcademicService.Infrastructure.Persistence.Contexts;
using SIA.AcademicService.IntegrationTests.Infrastructure;

namespace SIA.AcademicService.IntegrationTests.ServiceComplementaries;

public sealed class ServiceComplementariesIsolationTests : IClassFixture<AcademicApiFactory>, IAsyncLifetime
{
    private static readonly DateTime FixedCreatedAtUtc = new(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc);
    private readonly AcademicApiFactory _factory;

    public ServiceComplementariesIsolationTests(AcademicApiFactory factory)
    {
        _factory = factory;
    }

    public Task InitializeAsync() => _factory.InitializeDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetById_WithoutToken_ShouldReturnUnauthorized()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync($"/api/service-complementaries/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetById_WithDifferentTenantToken_ShouldReturnNotFound()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var (sc, _) = await SeedServiceComplementaryAsync(tenantAId, "SC-GET-A");

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.GetAsync($"/api/service-complementaries/{sc.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetById_WithOwnerTenantToken_ShouldReturnOk()
    {
        var tenantAId = Guid.NewGuid();
        var (sc, _) = await SeedServiceComplementaryAsync(tenantAId, "SC-OWN-A");

        var client = CreateAuthenticatedClient(tenantAId);
        var response = await client.GetAsync($"/api/service-complementaries/{sc.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Search_WithDifferentTenantToken_ShouldNotIncludeOtherTenantItem()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var (scA, _) = await SeedServiceComplementaryAsync(tenantAId, "SC-FLT-A");
        var (scB, _) = await SeedServiceComplementaryAsync(tenantBId, "SC-FLT-B");

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.GetAsync("/api/service-complementaries/Filter");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains(scB.Id.ToString(), content);
        Assert.DoesNotContain(scA.Id.ToString(), content);
    }

    [Fact]
    public async Task Update_WithDifferentTenantToken_ShouldReturnNotFound_AndNotModifyDatabase()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var (sc, _) = await SeedServiceComplementaryAsync(tenantAId, "SC-UPD-A");

        var request = new UpdateServiceComplementaryRequest
        {
            Type = false,
            Credit = 99
        };

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.PutAsJsonAsync($"/api/service-complementaries/{sc.Id}", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var scope = _factory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
        var persisted = await dbContext.ServiceComplementaries.AsNoTracking().SingleAsync(x => x.Id == sc.Id);
        Assert.Equal(4, persisted.Credit);
        Assert.Null(persisted.UpdatedAtUtc);
    }

    [Fact]
    public async Task SoftDelete_WithDifferentTenantToken_ShouldReturnNotFound_AndNotModifyDatabase()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var (sc, _) = await SeedServiceComplementaryAsync(tenantAId, "SC-DEL-A");

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.DeleteAsync($"/api/service-complementaries/{sc.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var scope = _factory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
        var persisted = await dbContext.ServiceComplementaries.AsNoTracking().SingleAsync(x => x.Id == sc.Id);
        Assert.True(persisted.Status);
        Assert.Null(persisted.UpdatedAtUtc);
    }

    [Fact]
    public async Task Create_WithOwnerTenantToken_ShouldReturnCreated()
    {
        var tenantAId = Guid.NewGuid();
        var (_, plan) = await SeedServiceComplementaryAsync(tenantAId, "SC-NEW-A");

        var request = new CreateServiceComplementaryRequest
        {
            StudyPlanId = plan.Id,
            Type = true,
            Credit = 6
        };

        var client = CreateAuthenticatedClient(tenantAId);
        var response = await client.PostAsJsonAsync("/api/service-complementaries", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CreateServiceComplementaryResponse>();
        Assert.NotNull(created);
        Assert.Equal(tenantAId, created.TenantId);
        Assert.Equal(6, created.Credit);
    }

    private HttpClient CreateAuthenticatedClient(Guid tenantId)
    {
        var client = _factory.CreateClient();
        var token = JwtTokenFactory.Create(Guid.NewGuid(), tenantId);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<(ServiceComplementary Sc, StudyPlan Plan)> SeedServiceComplementaryAsync(Guid tenantId, string code)
    {
        var program = new EducationalProgram(tenantId, $"EP-{code}", $"Programa {code}", "Licenciatura", FixedCreatedAtUtc);
        var plan = new StudyPlan(tenantId, program.Id, $"SP-{code}", $"Plan {code}", "1.0", new DateOnly(2026, 8, 1), FixedCreatedAtUtc);
        var sc = new ServiceComplementary(tenantId, plan.Id, true, 4, FixedCreatedAtUtc);

        using var scope = _factory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
        dbContext.EducationalPrograms.Add(program);
        dbContext.StudyPlans.Add(plan);
        dbContext.ServiceComplementaries.Add(sc);
        await dbContext.SaveChangesAsync();
        return (sc, plan);
    }
}
