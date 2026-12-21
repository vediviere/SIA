using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIA.AcademicService.Contracts.Requests.EducationalProgramsRequest;
using SIA.AcademicService.Contracts.Responses.EducationalProgramsResponse;
using SIA.AcademicService.Domain.Entities;
using SIA.AcademicService.Infrastructure.Persistence.Contexts;
using SIA.AcademicService.IntegrationTests.Infrastructure;

namespace SIA.AcademicService.IntegrationTests.EducationalPrograms;

public sealed class EducationalProgramsIsolationTests : IClassFixture<AcademicApiFactory>, IAsyncLifetime
{
    private static readonly DateTime FixedCreatedAtUtc = new(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc);
    private readonly AcademicApiFactory _factory;

    public EducationalProgramsIsolationTests(AcademicApiFactory factory)
    {
        _factory = factory;
    }

    public Task InitializeAsync() => _factory.InitializeDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetById_WithoutToken_ShouldReturnUnauthorized()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync($"/api/EducationalPrograms/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetById_WithDifferentTenantToken_ShouldReturnNotFound()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var program = await SeedProgramAsync(tenantAId, "EP-GET-A");

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.GetAsync($"/api/EducationalPrograms/{program.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetById_WithOwnerTenantToken_ShouldReturnOk()
    {
        var tenantAId = Guid.NewGuid();
        var program = await SeedProgramAsync(tenantAId, "EP-OWN-A");

        var client = CreateAuthenticatedClient(tenantAId);
        var response = await client.GetAsync($"/api/EducationalPrograms/{program.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Search_WithDifferentTenantToken_ShouldNotIncludeOtherTenantProgram()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var programA = await SeedProgramAsync(tenantAId, "EP-FLT-A");
        var programB = await SeedProgramAsync(tenantBId, "EP-FLT-B");

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.GetAsync("/api/EducationalPrograms/Filter");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains(programB.Id.ToString(), content);
        Assert.DoesNotContain(programA.Id.ToString(), content);
    }

    [Fact]
    public async Task Update_WithDifferentTenantToken_ShouldReturnNotFound_AndNotModifyDatabase()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var program = await SeedProgramAsync(tenantAId, "EP-UPD-A");

        var request = new UpdateEducationalProgramsRequest
        {
            Code = "EP-HACK",
            Name = "Modificado por otro tenant",
            Level = "Maestría"
        };

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.PutAsJsonAsync($"/api/EducationalPrograms/{program.Id}", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var scope = _factory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
        var persisted = await dbContext.EducationalPrograms.AsNoTracking().SingleAsync(x => x.Id == program.Id);
        Assert.Equal("EP-UPD-A", persisted.Code);
        Assert.Null(persisted.UpdatedAtUtc);
    }

    [Fact]
    public async Task Deactivate_WithDifferentTenantToken_ShouldReturnNotFound_AndNotModifyDatabase()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var program = await SeedProgramAsync(tenantAId, "EP-DEL-A");

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.DeleteAsync($"/api/EducationalPrograms/{program.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var scope = _factory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
        var persisted = await dbContext.EducationalPrograms.AsNoTracking().SingleAsync(x => x.Id == program.Id);
        Assert.True(persisted.Status);
        Assert.Null(persisted.UpdatedAtUtc);
    }

    [Fact]
    public async Task Create_WithOwnerTenantToken_ShouldReturnCreated()
    {
        var tenantAId = Guid.NewGuid();
        var request = new CreateEducationalProgramsRequest
        {
            Code = "EP-NEW-A",
            Name = "Ingeniería de Prueba",
            Level = "Licenciatura"
        };

        var client = CreateAuthenticatedClient(tenantAId);
        var response = await client.PostAsJsonAsync("/api/EducationalPrograms", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CreateEducationalProgramsResponse>();
        Assert.NotNull(created);
        Assert.Equal(tenantAId, created.TenantId);
        Assert.Equal("EP-NEW-A", created.Code);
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
}
