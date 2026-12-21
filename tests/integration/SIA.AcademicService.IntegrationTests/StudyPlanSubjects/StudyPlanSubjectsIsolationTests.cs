using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIA.AcademicService.Contracts.Requests.StudyPlanSubjects;
using SIA.AcademicService.Contracts.Responses.StudyPlanSubjects;
using SIA.AcademicService.Domain.Entities;
using SIA.AcademicService.Infrastructure.Persistence.Contexts;
using SIA.AcademicService.IntegrationTests.Infrastructure;

namespace SIA.AcademicService.IntegrationTests.StudyPlanSubjects;

public sealed class StudyPlanSubjectsIsolationTests : IClassFixture<AcademicApiFactory>, IAsyncLifetime
{
    private static readonly DateTime FixedCreatedAtUtc = new(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc);
    private readonly AcademicApiFactory _factory;

    public StudyPlanSubjectsIsolationTests(AcademicApiFactory factory)
    {
        _factory = factory;
    }

    public Task InitializeAsync() => _factory.InitializeDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetById_WithoutToken_ShouldReturnUnauthorized()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync($"/api/study-plan-subjects/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetById_WithDifferentTenantToken_ShouldReturnNotFound()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var (sps, _, _) = await SeedStudyPlanSubjectAsync(tenantAId, "SPS-GET-A");

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.GetAsync($"/api/study-plan-subjects/{sps.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetById_WithOwnerTenantToken_ShouldReturnOk()
    {
        var tenantAId = Guid.NewGuid();
        var (sps, _, _) = await SeedStudyPlanSubjectAsync(tenantAId, "SPS-OWN-A");

        var client = CreateAuthenticatedClient(tenantAId);
        var response = await client.GetAsync($"/api/study-plan-subjects/{sps.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Search_WithDifferentTenantToken_ShouldNotIncludeOtherTenantItem()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var (spsA, _, _) = await SeedStudyPlanSubjectAsync(tenantAId, "SPS-FLT-A");
        var (spsB, _, _) = await SeedStudyPlanSubjectAsync(tenantBId, "SPS-FLT-B");

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.GetAsync("/api/study-plan-subjects/Filter");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains(spsB.Id.ToString(), content);
        Assert.DoesNotContain(spsA.Id.ToString(), content);
    }

    [Fact]
    public async Task Update_WithDifferentTenantToken_ShouldReturnNotFound_AndNotModifyDatabase()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var (sps, _, _) = await SeedStudyPlanSubjectAsync(tenantAId, "SPS-UPD-A");

        var request = new UpdateStudyPlanSubjectRequest
        {
            Semester = 8,
            Credits = 4,
            IsRequired = false
        };

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.PutAsJsonAsync($"/api/study-plan-subjects/{sps.Id}", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var scope = _factory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
        var persisted = await dbContext.StudyPlanSubjects.AsNoTracking().SingleAsync(x => x.Id == sps.Id);
        Assert.Equal(1, persisted.Semester);
        Assert.Null(persisted.UpdatedAtUtc);
    }

    [Fact]
    public async Task SoftDelete_WithDifferentTenantToken_ShouldReturnNotFound_AndNotModifyDatabase()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var (sps, _, _) = await SeedStudyPlanSubjectAsync(tenantAId, "SPS-DEL-A");

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.DeleteAsync($"/api/study-plan-subjects/{sps.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var scope = _factory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
        var persisted = await dbContext.StudyPlanSubjects.AsNoTracking().SingleAsync(x => x.Id == sps.Id);
        Assert.True(persisted.Status);
        Assert.Null(persisted.UpdatedAtUtc);
    }

    [Fact]
    public async Task Create_WithOwnerTenantToken_ShouldReturnCreated()
    {
        var tenantAId = Guid.NewGuid();
        var (_, plan, _) = await SeedStudyPlanSubjectAsync(tenantAId, "SPS-NEW-A");

        var newSubject = new Subject(tenantAId, "SUB-NEW-SPS", "Materia Nueva", 2, 2, 4, 2, FixedCreatedAtUtc);
        using (var scope = _factory.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
            dbContext.Subjects.Add(newSubject);
            await dbContext.SaveChangesAsync();
        }

        var request = new CreateStudyPlanSubjectRequest
        {
            StudyPlanId = plan.Id,
            SubjectId = newSubject.Id,
            Semester = 2,
            Credits = 4,
            IsRequired = false
        };

        var client = CreateAuthenticatedClient(tenantAId);
        var response = await client.PostAsJsonAsync("/api/study-plan-subjects", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CreateStudyPlanSubjectResponse>();
        Assert.NotNull(created);
        Assert.Equal(tenantAId, created.TenantId);
    }


    private HttpClient CreateAuthenticatedClient(Guid tenantId)
    {
        var client = _factory.CreateClient();
        var token = JwtTokenFactory.Create(Guid.NewGuid(), tenantId);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<(StudyPlanSubject Sps, StudyPlan Plan, Subject Subject)> SeedStudyPlanSubjectAsync(Guid tenantId, string code)
    {
        var program = new EducationalProgram(tenantId, $"EP-{code}", $"Programa {code}", "Licenciatura", FixedCreatedAtUtc);
        var plan = new StudyPlan(tenantId, program.Id, $"SP-{code}", $"Plan {code}", "1.0", new DateOnly(2026, 8, 1), FixedCreatedAtUtc);
        var subject = new Subject(tenantId, $"SUB-{code}", $"Materia {code}", 2, 2, 4, 1, FixedCreatedAtUtc);
        var sps = new StudyPlanSubject(tenantId, plan.Id, subject.Id, 1, 4, false, FixedCreatedAtUtc);

        using var scope = _factory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
        dbContext.EducationalPrograms.Add(program);
        dbContext.StudyPlans.Add(plan);
        dbContext.Subjects.Add(subject);
        dbContext.StudyPlanSubjects.Add(sps);
        await dbContext.SaveChangesAsync();
        return (sps, plan, subject);
    }
}
