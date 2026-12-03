using Microsoft.AspNetCore.Http;
using SIA.SchedulingService.Application.Common.Exceptions;
using SIA.SchedulingService.Application.Interfaces.ExternalServices;
using System.Net.Http.Json;

namespace SIA.SchedulingService.Infrastructure.ExternalServices;

public sealed class AcademicStaffServiceClient : IAcademicStaffServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AcademicStaffServiceClient(HttpClient httpClient, IHttpContextAccessor httpContextAccessor)
    {
        _httpClient = httpClient;
        _httpContextAccessor = httpContextAccessor;

    }

    public async Task<IReadOnlyList<CandidateTeacherDto>> GetCandidateTeachersAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _httpClient.GetAsync($"api/teachers/candidates?tenantId={tenantId}", cancellationToken);

            response.EnsureSuccessStatusCode();

            var candidates = await response.Content.ReadFromJsonAsync<List<CandidateTeacherDto>>(cancellationToken: cancellationToken);

            return candidates ?? new List<CandidateTeacherDto>();
        }
        catch (HttpRequestException)
        {
            throw new AcademicStaffServiceUnavailableException();
        }
    }

    public async Task<CandidateTeacherDto?> GetTeacherAsync(Guid tenantId, Guid teacherId, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _httpClient.GetAsync($"api/teachers/{tenantId}/{teacherId}", cancellationToken);

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            var options = new System.Text.Json.JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            return await response.Content.ReadFromJsonAsync<CandidateTeacherDto>(options, cancellationToken);
        }
        catch (HttpRequestException)
        {
            throw new AcademicStaffServiceUnavailableException();
        }
    }

    public async Task<Guid?> GetCurrentTeacherIdAsync(CancellationToken cancellationToken)
    {
        var authHeader = _httpContextAccessor.HttpContext?.Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(authHeader))
        {
            return null;
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "api/teachers/me");
            request.Headers.TryAddWithoutValidation("Authorization", authHeader);
            using var response = await _httpClient.SendAsync(request, cancellationToken);

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound ||
                response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                return null;
            }
            response.EnsureSuccessStatusCode();

            var teacherId = await response.Content.ReadFromJsonAsync<Guid>(cancellationToken: cancellationToken);
            return teacherId == Guid.Empty ? null : teacherId;
        }
        catch (HttpRequestException)
        {
            throw new AcademicStaffServiceUnavailableException();
        }
    }
}