using System.Collections.Concurrent;
using System.Net;

namespace SIA.TeacherBff.Tests.Support;

/// <summary>
/// Estado compartido del DocumentsService simulado: la respuesta que debe dar y las solicitudes que recibió.
/// </summary>
public sealed class FakeDocumentsService
{
    private readonly ConcurrentQueue<CapturedRequest> _requests = new();

    public Func<HttpRequestMessage, HttpResponseMessage> Respond { get; set; } =
        _ => new HttpResponseMessage(HttpStatusCode.NotFound);

    public IReadOnlyList<CapturedRequest> Requests => _requests.ToList();

    public void Reset(Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        _requests.Clear();
        Respond = respond;
    }

    internal void Capture(HttpRequestMessage request)
    {
        _requests.Enqueue(new CapturedRequest(
            request.RequestUri?.PathAndQuery ?? string.Empty,
            request.Headers.Authorization?.ToString(),
            request.Headers.TryGetValues("X-Correlation-Id", out var values) ? values.SingleOrDefault() : null));
    }
}

public sealed record CapturedRequest(string PathAndQuery, string? Authorization, string? CorrelationId);

public sealed class FakeDocumentsHandler(FakeDocumentsService service) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        service.Capture(request);

        return Task.FromResult(service.Respond(request));
    }
}
