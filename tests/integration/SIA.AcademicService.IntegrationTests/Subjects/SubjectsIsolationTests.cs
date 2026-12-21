using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIA.AcademicService.Contracts.Requests.Subjects;
using SIA.AcademicService.Contracts.Responses.Subjects;
using SIA.AcademicService.Domain.Entities;
using SIA.AcademicService.Infrastructure.Persistence.Contexts;
using SIA.AcademicService.IntegrationTests.Infrastructure;

namespace SIA.AcademicService.IntegrationTests.Subjects;

public sealed class SubjectsIsolationTests : IClassFixture<AcademicApiFactory>, IAsyncLifetime
{
    private static readonly DateTime FixedCreatedAtUtc = new(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc);
    private readonly AcademicApiFactory _factory;

    public SubjectsIsolationTests(AcademicApiFactory factory)
    {
        _factory = factory;
    }

    public Task InitializeAsync() => _factory.InitializeDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetById_WithoutToken_ShouldReturnUnauthorized()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync($"/api/subjects/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetById_WithDifferentTenantToken_ShouldReturnNotFound()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var subject = await SeedSubjectAsync(tenantAId, "SUB-GET-A");

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.GetAsync($"/api/subjects/{subject.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetById_WithOwnerTenantToken_ShouldReturnOk()
    {
        var tenantAId = Guid.NewGuid();
        var subject = await SeedSubjectAsync(tenantAId, "SUB-OWN-A");

        var client = CreateAuthenticatedClient(tenantAId);
        var response = await client.GetAsync($"/api/subjects/{subject.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Search_WithDifferentTenantToken_ShouldNotIncludeOtherTenantSubject()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var subjectA = await SeedSubjectAsync(tenantAId, "SUB-FLT-A");
        var subjectB = await SeedSubjectAsync(tenantBId, "SUB-FLT-B");

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.GetAsync("/api/subjects/Filter");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains(subjectB.Id.ToString(), content);
        Assert.DoesNotContain(subjectA.Id.ToString(), content);
    }

    [Fact]
    public async Task Update_WithDifferentTenantToken_ShouldReturnNotFound_AndNotModifyDatabase()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var subject = await SeedSubjectAsync(tenantAId, "SUB-UPD-A");

        var request = new UpdateSubjectRequest
        {
            Code = "SUB-HACK",
            Name = "Modificado por otro tenant",
            TheoryHours = 1,
            PracticeHours = 1,
            Credits = 2,
            Semester = 1
        };

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.PutAsJsonAsync($"/api/subjects/{subject.Id}", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var scope = _factory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
        var persisted = await dbContext.Subjects.AsNoTracking().SingleAsync(x => x.Id == subject.Id);
        Assert.Equal("SUB-UPD-A", persisted.Code);
        Assert.Null(persisted.UpdatedAtUtc);
    }

    [Fact]
    public async Task SoftDelete_WithDifferentTenantToken_ShouldReturnNotFound_AndNotModifyDatabase()
    {
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var subject = await SeedSubjectAsync(tenantAId, "SUB-DEL-A");

        var client = CreateAuthenticatedClient(tenantBId);
        var response = await client.DeleteAsync($"/api/subjects/{subject.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var scope = _factory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
        var persisted = await dbContext.Subjects.AsNoTracking().SingleAsync(x => x.Id == subject.Id);
        Assert.True(persisted.Status);
        Assert.Null(persisted.UpdatedAtUtc);
    }

    [Fact]
    public async Task Create_WithOwnerTenantToken_ShouldReturnCreated()
    {
        var tenantAId = Guid.NewGuid();
        var request = new CreateSubjectRequest
        {
            Code = "SUB-NEW-A",
            Name = "Materia Tenant A",
            TheoryHours = 2,
            PracticeHours = 2,
            Credits = 4,
            Semester = 1
        };

        var client = CreateAuthenticatedClient(tenantAId);
        var response = await client.PostAsJsonAsync("/api/subjects", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CreateSubjectResponse>();
        Assert.NotNull(created);
        Assert.Equal(tenantAId, created.TenantId);
        Assert.Equal("SUB-NEW-A", created.Code);
    }

    private HttpClient CreateAuthenticatedClient(Guid tenantId)
    {
        var client = _factory.CreateClient();
        var token = JwtTokenFactory.Create(Guid.NewGuid(), tenantId);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<Subject> SeedSubjectAsync(Guid tenantId, string code)
    {
        var subject = new Subject(tenantId, code, $"Materia {code}", 2, 2, 4, 1, FixedCreatedAtUtc);

        using var scope = _factory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
        dbContext.Subjects.Add(subject);
        await dbContext.SaveChangesAsync();
        return subject;
    }
}
