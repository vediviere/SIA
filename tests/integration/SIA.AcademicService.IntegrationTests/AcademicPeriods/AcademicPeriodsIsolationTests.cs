using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIA.AcademicService.Application.DTOs.AcademicPeriod;
using SIA.AcademicService.Contracts.Requests.AcademicPeriods;
using SIA.AcademicService.Contracts.Responses.AcademicPeriods;
using SIA.AcademicService.Domain.Entities;
using SIA.AcademicService.Infrastructure.Persistence.Contexts;
using SIA.AcademicService.IntegrationTests.Infrastructure;

namespace SIA.AcademicService.IntegrationTests.AcademicPeriods;

public sealed class AcademicPeriodsIsolationTests : IClassFixture<AcademicApiFactory>, IAsyncLifetime
{
    private static readonly DateTime FixedCreatedAtUtc = new(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc);
    private readonly AcademicApiFactory _factory;

    public AcademicPeriodsIsolationTests(AcademicApiFactory factory)
    {
        _factory = factory;
    }

    public Task InitializeAsync() => _factory.InitializeDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetById_WithoutToken_ShouldReturnUnauthorized()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync($"/api/academic-periods/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetById_WithDifferentTenantToken_ShouldReturnNotFound()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var period = await SeedAcademicPeriodAsync(tenantAId, "2026-GET-A");

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.GetAsync($"/api/academic-periods/{period.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetById_WithOwnerTenantToken_ShouldReturnOk()
    {
        var tenantAId = Guid.NewGuid();
        var period = await SeedAcademicPeriodAsync(tenantAId, "2026-OWN-A");

        var client = CreateAuthenticatedClient(tenantAId);
        var response = await client.GetAsync($"/api/academic-periods/{period.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<AcademicPeriodDto>();
        Assert.NotNull(dto);
        Assert.Equal(period.Id, dto.Id);
        Assert.Equal(tenantAId, dto.TenantId);
    }

    [Fact]
    public async Task Search_WithDifferentTenantToken_ShouldNotIncludeOtherTenantPeriod()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var periodA = await SeedAcademicPeriodAsync(tenantAId, "2026-FLT-A");
        var periodB = await SeedAcademicPeriodAsync(tenantBId, "2026-FLT-B");

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.GetAsync("/api/academic-periods/Filter?Page=1&PageSize=50");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var results = await response.Content.ReadFromJsonAsync<List<AcademicPeriodDto>>();
        Assert.NotNull(results);
        Assert.Contains(results, x => x.Id == periodB.Id);
        Assert.DoesNotContain(results, x => x.Id == periodA.Id);
    }

    [Fact]
    public async Task Update_WithDifferentTenantToken_ShouldReturnNotFound_AndNotModifyDatabase()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var period = await SeedAcademicPeriodAsync(tenantAId, "2026-UPD-A");

        var request = new UpdateAcademicPeriodRequest
        {
            Code = "2026-HACK",
            Name = "Modificado por otro tenant",
            StartDate = new DateOnly(2026, 8, 1),
            EndDate = new DateOnly(2026, 12, 31),
            AcademicLoadProcessStartDate = new DateOnly(2026, 7, 1),
            AcademicLoadProcessEndDate = new DateOnly(2026, 8, 15),
            EnrollmentProcessStartDate = new DateOnly(2026, 7, 15),
            EnrollmentProcessEndDate = new DateOnly(2026, 8, 31),
            PlanningSubmissionDate = new DateOnly(2026, 8, 10),
            FirstPartialGradeReportDate = new DateOnly(2026, 9, 30),
            SecondPartialGradeReportDate = new DateOnly(2026, 10, 31),
            ThirdPartialGradeReportDate = new DateOnly(2026, 11, 30),
            FinalMinutesSubmissionDate = new DateOnly(2027, 1, 15)
        };

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.PutAsJsonAsync($"/api/academic-periods/{period.Id}", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var scope = _factory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
        var persisted = await dbContext.AcademicPeriods.AsNoTracking().SingleAsync(x => x.Id == period.Id);
        Assert.Equal("2026-UPD-A", persisted.Code);
        Assert.Equal(period.Name, persisted.Name);
        Assert.Null(persisted.UpdatedAtUtc);
    }

    [Fact]
    public async Task Deactivate_WithDifferentTenantToken_ShouldReturnNotFound_AndNotModifyDatabase()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var period = await SeedAcademicPeriodAsync(tenantAId, "2026-DEL-A");

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.DeleteAsync($"/api/academic-periods/{period.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var scope = _factory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
        var persisted = await dbContext.AcademicPeriods.AsNoTracking().SingleAsync(x => x.Id == period.Id);
        Assert.True(persisted.Status);
        Assert.Null(persisted.UpdatedAtUtc);
    }

    [Fact]
    public async Task Create_WithOwnerTenantToken_ShouldReturnCreated()
    {
        var tenantAId = Guid.NewGuid();
        var request = new CreateAcademicPeriodRequest
        {
            Code = "2026-NEW-A",
            Name = "Periodo Creado Tenant A",
            StartDate = new DateOnly(2026, 1, 1),
            EndDate = new DateOnly(2026, 6, 30),
            AcademicLoadProcessStartDate = new DateOnly(2025, 11, 1),
            AcademicLoadProcessEndDate = new DateOnly(2025, 12, 15),
            EnrollmentProcessStartDate = new DateOnly(2025, 12, 1),
            EnrollmentProcessEndDate = new DateOnly(2026, 1, 15),
            PlanningSubmissionDate = new DateOnly(2025, 11, 15),
            FirstPartialGradeReportDate = new DateOnly(2026, 3, 15),
            SecondPartialGradeReportDate = new DateOnly(2026, 4, 15),
            ThirdPartialGradeReportDate = new DateOnly(2026, 5, 15),
            FinalMinutesSubmissionDate = new DateOnly(2026, 7, 15)
        };

        var client = CreateAuthenticatedClient(tenantAId);
        var response = await client.PostAsJsonAsync("/api/academic-periods", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CreateAcademicPeriodResponse>();
        Assert.NotNull(created);
        Assert.Equal(tenantAId, created.TenantId);
        Assert.Equal("2026-NEW-A", created.Code);
    }

    private HttpClient CreateAuthenticatedClient(Guid tenantId)
    {
        var client = _factory.CreateClient();
        var token = JwtTokenFactory.Create(Guid.NewGuid(), tenantId);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<AcademicPeriod> SeedAcademicPeriodAsync(Guid tenantId, string code)
    {
        var period = new AcademicPeriod(
            tenantId,
            code,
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
        dbContext.AcademicPeriods.Add(period);
        await dbContext.SaveChangesAsync();
        return period;
    }
}
