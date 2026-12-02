using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using SIA.IdentityService.Application.Common.Exceptions;
using SIA.IdentityService.Infrastructure.ExternalServices;

namespace SIA.IdentityService.Tests.Infrastructure.ExternalServices;

public sealed class AcademicStaffClientTests
{
    private const string ServiceKey = "clave-de-prueba";

    private static readonly Guid PersonId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid CorrelationId = Guid.NewGuid();

    [Fact]
    public async Task LinkAccountAsync_WhenAcademicStaffResponds200_ShouldReturnLinkAndSendExpectedRequest()
    {
        var handler = new StubHandler(_ => Json(HttpStatusCode.OK, new { personId = PersonId, userId = UserId, linked = true }));
        var client = CreateClient(handler);

        var response = await client.LinkAccountAsync(PersonId, UserId, "docente@institucion.edu.mx", CorrelationId, CancellationToken.None);

        Assert.True(response.Linked);
        Assert.Equal(PersonId, response.PersonId);
        Assert.Equal(UserId, response.UserId);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Equal($"/api/internal/persons/{PersonId}/account-link", request.Path);
        Assert.Equal(ServiceKey, request.ServiceKey);
        Assert.Equal(CorrelationId.ToString(), request.CorrelationId);

        using var body = JsonDocument.Parse(request.Body!);
        Assert.Equal(UserId, body.RootElement.GetProperty("userId").GetGuid());
        Assert.Equal("docente@institucion.edu.mx", body.RootElement.GetProperty("email").GetString());
    }

    [Fact]
    public async Task UnlinkAccountAsync_WhenAcademicStaffResponds204_ShouldSendExpectedRequest()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.NoContent));
        var client = CreateClient(handler);

        await client.UnlinkAccountAsync(PersonId, UserId, CorrelationId, CancellationToken.None);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Delete, request.Method);
        Assert.Equal($"/api/internal/persons/{PersonId}/account-link/{UserId}", request.Path);
        Assert.Equal(ServiceKey, request.ServiceKey);
        Assert.Equal(CorrelationId.ToString(), request.CorrelationId);
    }

    [Fact]
    public async Task LinkAccountAsync_WhenAcademicStaffResponds404_ShouldThrowNotFound()
    {
        var client = CreateClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound)));

        await Assert.ThrowsAsync<AcademicStaffPersonNotFoundException>(() => LinkAsync(client));
    }

    [Fact]
    public async Task LinkAccountAsync_WhenAcademicStaffResponds409_ShouldThrowConflict()
    {
        var client = CreateClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.Conflict)));

        await Assert.ThrowsAsync<AcademicStaffLinkConflictException>(() => LinkAsync(client));
    }

    [Fact]
    public async Task UnlinkAccountAsync_WhenAcademicStaffResponds409_ShouldThrowConflict()
    {
        var client = CreateClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.Conflict)));

        await Assert.ThrowsAsync<AcademicStaffLinkConflictException>(
            () => client.UnlinkAccountAsync(PersonId, UserId, CorrelationId, CancellationToken.None));
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.Accepted)]
    [InlineData((HttpStatusCode)418)]
    public async Task LinkAccountAsync_WhenAcademicStaffRespondsUnexpectedStatus_ShouldThrowBadGatewayWithoutRetry(HttpStatusCode statusCode)
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(statusCode));
        var client = CreateClient(handler);

        await Assert.ThrowsAsync<AcademicStaffInvalidResponseException>(() => LinkAsync(client));

        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData("no es json")]
    [InlineData("null")]
    [InlineData("{}")]
    public async Task LinkAccountAsync_WhenBodyIsInvalid_ShouldThrowBadGateway(string body)
    {
        var client = CreateClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        }));

        await Assert.ThrowsAsync<AcademicStaffInvalidResponseException>(() => LinkAsync(client));
    }

    [Fact]
    public async Task LinkAccountAsync_WhenResponseDoesNotMatchRequest_ShouldThrowBadGateway()
    {
        var client = CreateClient(new StubHandler(_ => Json(HttpStatusCode.OK, new { personId = Guid.NewGuid(), userId = UserId, linked = true })));

        await Assert.ThrowsAsync<AcademicStaffInvalidResponseException>(() => LinkAsync(client));
    }

    [Fact]
    public async Task LinkAccountAsync_WhenAcademicStaffTimesOut_ShouldThrowServiceUnavailableWithoutRetry()
    {
        var handler = new StubHandler(async cancellationToken =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var client = CreateClient(handler, TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAsync<AcademicStaffServiceUnavailableException>(() => LinkAsync(client));

        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task LinkAccountAsync_WhenAcademicStaffIsUnreachable_ShouldThrowServiceUnavailable()
    {
        Func<CancellationToken, HttpResponseMessage> refuseConnection =
            _ => throw new HttpRequestException(HttpRequestError.ConnectionError, "Conexión rechazada");
        var client = CreateClient(new StubHandler(refuseConnection));

        await Assert.ThrowsAsync<AcademicStaffServiceUnavailableException>(() => LinkAsync(client));
    }

    [Fact]
    public async Task LinkAccountAsync_WhenCallerCancels_ShouldPropagateCancellation()
    {
        var handler = new StubHandler(async cancellationToken =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var client = CreateClient(handler);
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => client.LinkAccountAsync(PersonId, UserId, "docente@institucion.edu.mx", CorrelationId, cancellation.Token));
    }

    [Fact]
    public async Task LinkAccountAsync_WhenServiceKeyIsNotConfigured_ShouldNotSendServiceKeyHeader()
    {
        var handler = new StubHandler(_ => Json(HttpStatusCode.OK, new { personId = PersonId, userId = UserId, linked = true }));
        var client = CreateClient(handler, serviceKey: string.Empty);

        await LinkAsync(client);

        Assert.Null(Assert.Single(handler.Requests).ServiceKey);
    }

    [Fact]
    public void Options_Timeout_ShouldBeFiveSeconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(5), AcademicStaffServiceOptions.Timeout);
    }

    private static Task LinkAsync(AcademicStaffClient client)
    {
        return client.LinkAccountAsync(PersonId, UserId, "docente@institucion.edu.mx", CorrelationId, CancellationToken.None);
    }

    private static AcademicStaffClient CreateClient(StubHandler handler, TimeSpan? timeout = null, string serviceKey = ServiceKey)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://academic-staff.test"),
            Timeout = timeout ?? AcademicStaffServiceOptions.Timeout
        };

        var options = new AcademicStaffServiceOptions
        {
            BaseUrl = "http://academic-staff.test",
            ServiceKey = serviceKey
        };

        return new AcademicStaffClient(httpClient, options, NullLogger<AcademicStaffClient>.Instance);
    }

    private static HttpResponseMessage Json(HttpStatusCode statusCode, object body)
    {
        return new HttpResponseMessage(statusCode)
        {
            Content = JsonContent.Create(body)
        };
    }

    private sealed record CapturedRequest(HttpMethod Method, string Path, string? ServiceKey, string? CorrelationId, string? Body);

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<CancellationToken, Task<HttpResponseMessage>> _respond;

        public StubHandler(Func<CancellationToken, HttpResponseMessage> respond)
        {
            _respond = cancellationToken => Task.FromResult(respond(cancellationToken));
        }

        public StubHandler(Func<CancellationToken, Task<HttpResponseMessage>> respond)
        {
            _respond = respond;
        }

        public List<CapturedRequest> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);

            Requests.Add(new CapturedRequest(
                request.Method,
                request.RequestUri!.AbsolutePath,
                request.Headers.TryGetValues(AcademicStaffClient.ServiceKeyHeaderName, out var keys) ? keys.Single() : null,
                request.Headers.TryGetValues(AcademicStaffClient.CorrelationHeaderName, out var ids) ? ids.Single() : null,
                body));

            return await _respond(cancellationToken);
        }
    }
}
