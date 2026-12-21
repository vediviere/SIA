using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using SIA.AcademicService.Contracts.Responses.AcademicContext;
using SIA.AcademicService.Domain.Entities;
using SIA.AcademicService.Infrastructure.Persistence.Contexts;
using SIA.AcademicService.IntegrationTests.Infrastructure;

namespace SIA.AcademicService.IntegrationTests.AcademicContext;

public sealed class AcademicContextIsolationTests : IClassFixture<AcademicApiFactory>, IAsyncLifetime
{
    private static readonly DateTime FixedCreatedAtUtc = new(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc);
    private readonly AcademicApiFactory _factory;

    public AcademicContextIsolationTests(AcademicApiFactory factory)
    {
        _factory = factory;
    }

    public Task InitializeAsync() => _factory.InitializeDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetAcademicContext_WithoutToken_ShouldReturnUnauthorized()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync($"/api/academic-context/educational-programs/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAcademicContext_WithDifferentTenantToken_ShouldReturnNotFound()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var program = await SeedEducationalProgramAsync(tenantAId, "CTX-A-01");

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.GetAsync($"/api/academic-context/educational-programs/{program.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetAcademicContext_WithOwnerTenantToken_ShouldReturnOk()
    {
        var tenantAId = Guid.NewGuid();
        var program = await SeedEducationalProgramAsync(tenantAId, "CTX-OWN-01");

        var client = CreateAuthenticatedClient(tenantAId);
        var response = await client.GetAsync($"/api/academic-context/educational-programs/{program.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<GetAcademicContextResponse>();
        Assert.NotNull(result);
    }

    private HttpClient CreateAuthenticatedClient(Guid tenantId)
    {
        var client = _factory.CreateClient();
        var token = JwtTokenFactory.Create(Guid.NewGuid(), tenantId);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<EducationalProgram> SeedEducationalProgramAsync(Guid tenantId, string code)
    {
        var program = new EducationalProgram(tenantId, code, $"Programa {code}", "Licenciatura", FixedCreatedAtUtc);
        var studyPlan = new StudyPlan(tenantId, program.Id, $"SP-{code}", $"Plan {code}", "1.0", new DateOnly(2026, 8, 1), FixedCreatedAtUtc);
        var period = new AcademicPeriod(
            tenantId,
            $"PER-{code}",
            $"Periodo {code}",
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 6, 30),
            new DateOnly(2025, 11, 1),
            new DateOnly(2025, 12, 15),
            new DateOnly(2025, 12, 1),
            new DateOnly(2026, 1, 15),
            new DateOnly(2025, 11, 15),
            new DateOnly(2026, 3, 15),
            new DateOnly(2026, 4, 15),
            new DateOnly(2026, 5, 15),
            new DateOnly(2026, 7, 15),
            FixedCreatedAtUtc);

        using var scope = _factory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
        dbContext.EducationalPrograms.Add(program);
        dbContext.StudyPlans.Add(studyPlan);
        dbContext.AcademicPeriods.Add(period);
        await dbContext.SaveChangesAsync();
        return program;
    }
}
