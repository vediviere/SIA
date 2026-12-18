using System.Net;
using System.Net.Http.Json;
using SIA.TeacherBff.Configuration;
using SIA.TeacherBff.Infrastructure.Errors;

namespace SIA.TeacherBff.Clients.Staff;

public interface IStaffProfileClient
{
    Task<Guid?> GetCurrentTeacherIdAsync(CancellationToken cancellationToken);
}

public sealed class StaffProfileClient(HttpClient httpClient) : IStaffProfileClient
{
    private const string CurrentProfilePath = "api/internal/staff-profiles/me";

    public async Task<Guid?> GetCurrentTeacherIdAsync(CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, CurrentProfilePath);
        using var response = await httpClient.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureInternalSuccess(ServiceConfig.Staff);

        var profile = await response.Content.ReadFromJsonAsync<StaffProfileDto>(cancellationToken);
        return profile?.TeacherId;
    }
}
