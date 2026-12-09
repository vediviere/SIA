using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SIA.IdentityService.Application.Common.Exceptions;
using SIA.IdentityService.Application.Interfaces.ExternalServices;
using SIA.IdentityService.Contracts.Responses.Users;

namespace SIA.IdentityService.Infrastructure.ExternalServices;

public sealed class AcademicStaffClient : IAcademicStaffClient
{
    public const string CorrelationHeaderName = "X-Correlation-Id";
    public const string ServiceKeyHeaderName = "X-Service-Key";

    private readonly HttpClient _httpClient;
    private readonly AcademicStaffServiceOptions _options;
    private readonly ILogger<AcademicStaffClient> _logger;

    public AcademicStaffClient(HttpClient httpClient, AcademicStaffServiceOptions options, ILogger<AcademicStaffClient> logger)
    {
        _httpClient = httpClient;
        _options = options;
        _logger = logger;
    }

    public async Task<LinkStaffProfileResponse> LinkAccountAsync(Guid personId, Guid userId, string email, Guid correlationId, CancellationToken cancellationToken)
    {
        using var request = CreateRequest(HttpMethod.Put, $"api/internal/persons/{personId}/account-link", correlationId);
        request.Content = JsonContent.Create(new AcademicStaffLinkRequest
        {
            UserId = userId,
            Email = email
        });

        using var response = await SendAsync(request, correlationId, cancellationToken);

        if (response.StatusCode != HttpStatusCode.OK)
        {
            throw MapFailure(response.StatusCode, correlationId);
        }

        var result = await ReadLinkResponseAsync(response, correlationId, cancellationToken);

        if (result.PersonId != personId || result.UserId != userId)
        {
            throw InvalidResponse(correlationId, "el vínculo devuelto no coincide con el solicitado");
        }

        return new LinkStaffProfileResponse
        {
            UserId = result.UserId,
            PersonId = result.PersonId,
            Linked = result.Linked
        };
    }

    public async Task UnlinkAccountAsync(Guid personId, Guid userId, Guid correlationId, CancellationToken cancellationToken)
    {
        using var request = CreateRequest(HttpMethod.Delete, $"api/internal/persons/{personId}/account-link/{userId}", correlationId);

        using var response = await SendAsync(request, correlationId, cancellationToken);

        if (response.StatusCode != HttpStatusCode.NoContent)
        {
            throw MapFailure(response.StatusCode, correlationId);
        }
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string path, Guid correlationId)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.TryAddWithoutValidation(CorrelationHeaderName, correlationId.ToString());

        if (!string.IsNullOrWhiteSpace(_options.ServiceKey))
        {
            request.Headers.TryAddWithoutValidation(ServiceKeyHeaderName, _options.ServiceKey);
        }

        return request;
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, Guid correlationId, CancellationToken cancellationToken)
    {
        try
        {
            return await _httpClient.SendAsync(request, cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(
                "AcademicStaffService no respondió dentro del tiempo límite. CorrelationId: {CorrelationId}.",
                correlationId);

            throw new AcademicStaffServiceUnavailableException();
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(
                "No fue posible conectar con AcademicStaffService ({ErrorType}). CorrelationId: {CorrelationId}.",
                exception.HttpRequestError,
                correlationId);

            throw new AcademicStaffServiceUnavailableException();
        }
    }

    private Exception MapFailure(HttpStatusCode statusCode, Guid correlationId)
    {
        return statusCode switch
        {
            HttpStatusCode.NotFound => new AcademicStaffPersonNotFoundException(),
            HttpStatusCode.Conflict => new AcademicStaffLinkConflictException(),
            _ => InvalidResponse(correlationId, $"estado {(int)statusCode}")
        };
    }

    private async Task<AcademicStaffLinkResponse> ReadLinkResponseAsync(HttpResponseMessage response, Guid correlationId, CancellationToken cancellationToken)
    {
        AcademicStaffLinkResponse? result;

        try
        {
            result = await response.Content.ReadFromJsonAsync<AcademicStaffLinkResponse>(cancellationToken: cancellationToken);
        }
        catch (JsonException)
        {
            throw InvalidResponse(correlationId, "cuerpo con formato inválido");
        }

        if (result is null || result.PersonId == Guid.Empty || result.UserId == Guid.Empty)
        {
            throw InvalidResponse(correlationId, "cuerpo vacío o incompleto");
        }

        return result;
    }

    private AcademicStaffInvalidResponseException InvalidResponse(Guid correlationId, string reason)
    {
        _logger.LogError(
            "AcademicStaffService respondió de forma inválida: {Reason}. CorrelationId: {CorrelationId}.",
            reason,
            correlationId);

        return new AcademicStaffInvalidResponseException();
    }

    private sealed record AcademicStaffLinkRequest
    {
        public required Guid UserId { get; init; }

        public required string Email { get; init; }
    }

    private sealed record AcademicStaffLinkResponse
    {
        public Guid PersonId { get; init; }

        public Guid UserId { get; init; }

        public bool Linked { get; init; }
    }
}
