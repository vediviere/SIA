using Microsoft.AspNetCore.Http;
using SIA.SchedulingService.Application.Common.Exceptions;
using SIA.SchedulingService.Application.Interfaces.ExternalServices;
using SIA.SchedulingService.Infrastructure.ExternalServices;
using System.Net;
using System.Net.Http.Json;

namespace SIA.SchedulingService.Tests.Infrastructure.ExternalServices;

public sealed class AcademicStaffServiceClientTests
{
    [Fact]
    public async Task GetCandidateTeachersAsync_ShouldRequestCandidatesRouteWithoutTenantIdAndPropagateBearerToken()
    {
        var tenantId = Guid.NewGuid();
        var expectedId = Guid.NewGuid();
        var handler = new RecordingHttpMessageHandler(_ =>
            JsonResponse(HttpStatusCode.OK, new List<CandidateTeacherDto>
            {
                new()
                {
                    TeacherId = expectedId,
                    ProfessionalProfile = "Ingeniería en Sistemas",
                    ContractHours = 20,
                    Status = true
                }
            }));

        var client = CreateClient(handler, bearerToken: "test-jwt-token");

        var result = await client.GetCandidateTeachersAsync(tenantId, CancellationToken.None);

        Assert.Single(result);
        Assert.Equal(expectedId, result[0].TeacherId);
        Assert.NotNull(handler.LastRequest);
        Assert.Equal(HttpMethod.Get, handler.LastRequest!.Method);
        Assert.Equal("https://localhost/api/teachers/candidates", handler.LastRequest.RequestUri!.ToString());
        Assert.DoesNotContain(tenantId.ToString(), handler.LastRequest.RequestUri.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Bearer", handler.LastRequest.Headers.Authorization?.Scheme);
        Assert.Equal("test-jwt-token", handler.LastRequest.Headers.Authorization?.Parameter);
    }

    [Fact]
    public async Task GetTeacherAsync_ShouldRequestTeacherByIdWithoutTenantIdAndPropagateBearerToken()
    {
        var tenantId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();
        var handler = new RecordingHttpMessageHandler(_ =>
            JsonResponse(HttpStatusCode.OK, new CandidateTeacherDto
            {
                TeacherId = teacherId,
                ProfessionalProfile = "Docente prueba",
                ContractHours = 20,
                Status = true
            }));

        var client = CreateClient(handler, bearerToken: "another-token");

        var result = await client.GetTeacherAsync(tenantId, teacherId, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(teacherId, result!.TeacherId);
        Assert.NotNull(handler.LastRequest);
        Assert.Equal(HttpMethod.Get, handler.LastRequest!.Method);
        Assert.Equal($"https://localhost/api/teachers/{teacherId}", handler.LastRequest.RequestUri!.ToString());
        Assert.DoesNotContain(tenantId.ToString(), handler.LastRequest.RequestUri.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Bearer", handler.LastRequest.Headers.Authorization?.Scheme);
        Assert.Equal("another-token", handler.LastRequest.Headers.Authorization?.Parameter);
    }

    [Fact]
    public async Task GetTeacherAsync_WhenNotFound_ShouldReturnNull()
    {
        var handler = new RecordingHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        var client = CreateClient(handler, bearerToken: null);

        var result = await client.GetTeacherAsync(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetCandidateTeachersAsync_WhenHttpRequestFails_ShouldThrowUnavailableException()
    {
        var handler = new RecordingHttpMessageHandler(_ => throw new HttpRequestException("Connection refused"));
        var client = CreateClient(handler, bearerToken: null);

        await Assert.ThrowsAsync<AcademicStaffServiceUnavailableException>(() =>
            client.GetCandidateTeachersAsync(Guid.NewGuid(), CancellationToken.None));
    }

    private static AcademicStaffServiceClient CreateClient(RecordingHttpMessageHandler innerHandler, string? bearerToken)
    {
        var httpContext = new DefaultHttpContext();
        if (!string.IsNullOrWhiteSpace(bearerToken))
        {
            httpContext.Request.Headers.Authorization = $"Bearer {bearerToken}";
        }

        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        var propagationHandler = new BearerTokenPropagationHandler(accessor)
        {
            InnerHandler = innerHandler
        };

        var httpClient = new HttpClient(propagationHandler)
        {
            BaseAddress = new Uri("https://localhost/")
        };

        return new AcademicStaffServiceClient(httpClient, accessor);
    }

    private static HttpResponseMessage JsonResponse<T>(HttpStatusCode statusCode, T payload) =>
        new(statusCode)
        {
            Content = JsonContent.Create(payload)
        };

    private sealed class RecordingHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public RecordingHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(_responder(request));
        }
    }
}
