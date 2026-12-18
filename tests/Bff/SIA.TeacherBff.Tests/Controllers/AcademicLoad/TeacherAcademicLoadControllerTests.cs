using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using SIA.TeacherBff.Clients.Scheduling;
using SIA.TeacherBff.Contracts.AcademicLoad;
using SIA.TeacherBff.Infrastructure.Errors;
using SIA.TeacherBff.Tests.Support;

namespace SIA.TeacherBff.Tests.Controllers.AcademicLoad;

public sealed class TeacherAcademicLoadControllerTests : IClassFixture<BffFactory>
{
    private readonly BffFactory _factory;

    public TeacherAcademicLoadControllerTests(BffFactory factory)
    {
        _factory = factory;
        _factory.StaffAndSchedulingService.Reset();
    }

    [Fact]
    public async Task GetApproved_WithoutToken_ReturnsUnauthorized()
    {
        using var client = CreateClient();
        var periodId = Guid.NewGuid();

        var response = await client.GetAsync($"/academic-load/approved/{periodId}");
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.NotNull(error);
        Assert.Equal("UNAUTHORIZED", error.Code);
    }

    [Fact]
    public async Task GetApproved_WithNonTeacherRole_ReturnsForbidden()
    {
        using var client = CreateClient();
        var tenantId = Guid.NewGuid();
        var periodId = Guid.NewGuid();
        var token = _factory.CreateToken(tenantId, "Student");

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/academic-load/approved/{periodId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetApproved_WithTeacherRole_ReturnsOnlyCurrentTeacherApprovedLoad()
    {
        using var client = CreateClient();
        var tenantId = Guid.NewGuid();
        var periodId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();
        var otherTeacherId = Guid.NewGuid();
        var token = _factory.CreateToken(tenantId, "Teacher");

        _factory.StaffAndSchedulingService.SetTeacherProfile(tenantId, "teacher-test-user", teacherId);
        _factory.StaffAndSchedulingService.SetApprovedLoads(
            tenantId,
            periodId,
            [
                new ApprovedAcademicLoadDto(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    teacherId,
                    Guid.NewGuid(),
                    periodId,
                    16,
                    4),
                new ApprovedAcademicLoadDto(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    otherTeacherId,
                    Guid.NewGuid(),
                    periodId,
                    20,
                    2)
            ]);

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/academic-load/approved/{periodId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.SendAsync(request);
        var items = await response.Content.ReadFromJsonAsync<List<ApprovedAcademicLoadResponse>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(items);
        Assert.Single(items);
        Assert.Equal(16, items[0].ClassHours);
        Assert.Equal(4, items[0].SupportHours);
        Assert.Equal(periodId, items[0].AcademicPeriodId);
    }

    [Fact]
    public async Task GetApproved_WhenNoApprovedLoadExists_ReturnsEmptyList()
    {
        using var client = CreateClient();
        var tenantId = Guid.NewGuid();
        var periodId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();
        var token = _factory.CreateToken(tenantId, "Teacher");

        _factory.StaffAndSchedulingService.SetTeacherProfile(tenantId, "teacher-test-user", teacherId);
        _factory.StaffAndSchedulingService.SetApprovedLoads(tenantId, periodId, []);

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/academic-load/approved/{periodId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.SendAsync(request);
        var items = await response.Content.ReadFromJsonAsync<List<ApprovedAcademicLoadResponse>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(items);
        Assert.Empty(items);
    }

    [Fact]
    public async Task GetApproved_CrossTenantWithoutProfileInCurrentTenant_DoesNotLeakOtherTenantData()
    {
        using var client = CreateClient();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var periodId = Guid.NewGuid();
        var teacherIdInTenantA = Guid.NewGuid();

        _factory.StaffAndSchedulingService.SetTeacherProfile(tenantA, "teacher-test-user", teacherIdInTenantA);
        _factory.StaffAndSchedulingService.SetApprovedLoads(
            tenantA,
            periodId,
            [
                new ApprovedAcademicLoadDto(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    teacherIdInTenantA,
                    Guid.NewGuid(),
                    periodId,
                    12,
                    2)
            ]);

        var tokenTenantB = _factory.CreateToken(tenantB, "Teacher");
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/academic-load/approved/{periodId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenTenantB);

        var response = await client.SendAsync(request);

        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetApproved_PropagatesBearerAndCorrelationIdToDownstreamClients()
    {
        using var client = CreateClient();
        var tenantId = Guid.NewGuid();
        var periodId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();
        var correlationId = Guid.NewGuid().ToString();
        var token = _factory.CreateToken(tenantId, "Teacher");

        _factory.StaffAndSchedulingService.SetTeacherProfile(tenantId, "teacher-test-user", teacherId);
        _factory.StaffAndSchedulingService.SetApprovedLoads(tenantId, periodId, []);

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/academic-load/approved/{periodId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("X-Correlation-Id", correlationId);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(correlationId, response.Headers.GetValues("X-Correlation-Id").Single());
        Assert.NotEmpty(_factory.StaffAndSchedulingService.Requests);
        Assert.All(_factory.StaffAndSchedulingService.Requests, outbound =>
        {
            Assert.Equal($"Bearer {token}", outbound.AuthorizationHeader);
            Assert.Equal(correlationId, outbound.CorrelationIdHeader);
        });
    }

    private HttpClient CreateClient()
    {
        return _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
    }
}
