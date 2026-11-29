using System.Net;
using System.Net.Http.Json;
using SIA.IdentityService.Application.Common.Exceptions;
using SIA.IdentityService.Application.Interfaces.ExternalServices;
using SIA.IdentityService.Contracts.Responses.Users;

namespace SIA.IdentityService.Infrastructure.ExternalServices;

public sealed class AcademicStaffClient : IAcademicStaffClient
{
    private const string CorrelationHeaderName = "X-Correlation-Id";
    private readonly HttpClient _httpClient;

    public AcademicStaffClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<LinkStaffProfileResponse> LinkAccountAsync(Guid personId, Guid userId, Guid correlationId, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"api/internal/persons/{personId}/account-link")
        {
            Content = JsonContent.Create(new AcademicStaffLinkRequest
            {
                UserId = userId
            })
        };

        request.Headers.TryAddWithoutValidation(CorrelationHeaderName, correlationId.ToString());

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new AcademicStaffPersonNotFoundException();
            }

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                throw new AcademicStaffLinkConflictException();
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new AcademicStaffServiceUnavailableException();
            }

            var result = await response.Content.ReadFromJsonAsync<AcademicStaffLinkResponse>(cancellationToken: cancellationToken);

            if (result is null)
            {
                throw new AcademicStaffServiceUnavailableException();
            }

            return new LinkStaffProfileResponse
            {
                UserId = result.UserId,
                PersonId = result.PersonId,
                Linked = result.Linked
            };
        }
        catch (HttpRequestException)
        {
            throw new AcademicStaffServiceUnavailableException();
        }
    }

    private sealed record AcademicStaffLinkRequest
    {
        public required Guid UserId { get; init; }
    }

    private sealed record AcademicStaffLinkResponse
    {
        public required Guid PersonId { get; init; }

        public required Guid UserId { get; init; }

        public required bool Linked { get; init; }
    }
}
