using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIA.AcademicService.Contracts.Requests.StudyPlans;
using SIA.AcademicService.Contracts.Responses.StudyPlans;
using SIA.AcademicService.Domain.Entities;
using SIA.AcademicService.Infrastructure.Persistence.Contexts;
using SIA.AcademicService.IntegrationTests.Infrastructure;

namespace SIA.AcademicService.IntegrationTests.StudyPlans;

public sealed class StudyPlansIsolationTests : IClassFixture<AcademicApiFactory>, IAsyncLifetime
{
    private static readonly DateTime FixedCreatedAtUtc = new(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc);
    private readonly AcademicApiFactory _factory;

    public StudyPlansIsolationTests(AcademicApiFactory factory)
    {
        _factory = factory;
    }

    public Task InitializeAsync() => _factory.InitializeDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetById_WithoutToken_ShouldReturnUnauthorized()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync($"/api/study-plans/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetById_WithDifferentTenantToken_ShouldReturnNotFound()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var plan = await SeedStudyPlanAsync(tenantAId, "SP-GET-A");

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.GetAsync($"/api/study-plans/{plan.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetById_WithOwnerTenantToken_ShouldReturnOk()
    {
        var tenantAId = Guid.NewGuid();
        var plan = await SeedStudyPlanAsync(tenantAId, "SP-OWN-A");

        var client = CreateAuthenticatedClient(tenantAId);
        var response = await client.GetAsync($"/api/study-plans/{plan.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Search_WithDifferentTenantToken_ShouldNotIncludeOtherTenantStudyPlan()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var planA = await SeedStudyPlanAsync(tenantAId, "SP-FLT-A");
        var planB = await SeedStudyPlanAsync(tenantBId, "SP-FLT-B");

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.GetAsync("/api/study-plans/Filter");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains(planB.Id.ToString(), content);
        Assert.DoesNotContain(planA.Id.ToString(), content);
    }

    [Fact]
    public async Task Update_WithDifferentTenantToken_ShouldReturnNotFound_AndNotModifyDatabase()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var plan = await SeedStudyPlanAsync(tenantAId, "SP-UPD-A");

        var request = new UpdateStudyPlanRequest
        {
            Code = "SP-HACK",
            Name = "Modificado por otro tenant",
            Version = "9.0",
            EffectiveFrom = new DateOnly(2027, 1, 1)
        };

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.PutAsJsonAsync($"/api/study-plans/{plan.Id}", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var scope = _factory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
        var persisted = await dbContext.StudyPlans.AsNoTracking().SingleAsync(x => x.Id == plan.Id);
        Assert.Equal("SP-UPD-A", persisted.Code);
        Assert.Null(persisted.UpdatedAtUtc);
    }

    [Fact]
    public async Task Deactivate_WithDifferentTenantToken_ShouldReturnNotFound_AndNotModifyDatabase()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var plan = await SeedStudyPlanAsync(tenantAId, "SP-DEL-A");

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.DeleteAsync($"/api/study-plans/{plan.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var scope = _factory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
        var persisted = await dbContext.StudyPlans.AsNoTracking().SingleAsync(x => x.Id == plan.Id);
        Assert.True(persisted.Status);
        Assert.Null(persisted.UpdatedAtUtc);
    }

    [Fact]
    public async Task Create_WithOwnerTenantToken_ShouldReturnCreated()
    {
        var tenantAId = Guid.NewGuid();
        var program = await SeedProgramAsync(tenantAId, "EP-FOR-SP");

        var request = new CreateStudyPlanRequest
        {
            EducationalProgramId = program.Id,
            Code = "SP-NEW-A",
            Name = "Plan Tenant A",
            Version = "1.0",
            EffectiveFrom = new DateOnly(2026, 8, 1)
        };

        var client = CreateAuthenticatedClient(tenantAId);
        var response = await client.PostAsJsonAsync("/api/study-plans", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CreateStudyPlanResponse>();
        Assert.NotNull(created);
        Assert.Equal(tenantAId, created.TenantId);
        Assert.Equal("SP-NEW-A", created.Code);
    }

    private HttpClient CreateAuthenticatedClient(Guid tenantId)
    {
        var client = _factory.CreateClient();
        var token = JwtTokenFactory.Create(Guid.NewGuid(), tenantId);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<EducationalProgram> SeedProgramAsync(Guid tenantId, string code)
    {
        var program = new EducationalProgram(tenantId, code, $"Programa {code}", "Licenciatura", FixedCreatedAtUtc);

        using var scope = _factory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
        dbContext.EducationalPrograms.Add(program);
        await dbContext.SaveChangesAsync();
        return program;
    }

    private async Task<StudyPlan> SeedStudyPlanAsync(Guid tenantId, string code)
    {
        var program = await SeedProgramAsync(tenantId, $"EP-{code}");
        var plan = new StudyPlan(
            tenantId,
            program.Id,
            code,
            $"Plan {code}",
            "1.0",
            new DateOnly(2026, 8, 1),
            FixedCreatedAtUtc);

        using var scope = _factory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
        dbContext.StudyPlans.Add(plan);
        await dbContext.SaveChangesAsync();
        return plan;
    }
}
