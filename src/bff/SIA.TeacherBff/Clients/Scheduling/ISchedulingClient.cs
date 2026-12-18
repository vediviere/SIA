using System.Net;
using System.Net.Http.Json;
using SIA.TeacherBff.Configuration;
using SIA.TeacherBff.Infrastructure.Errors;

namespace SIA.TeacherBff.Clients.Scheduling;

public interface ISchedulingClient
{
    Task<IReadOnlyList<ApprovedAcademicLoadDto>> GetApprovedAcademicLoadAsync(
        Guid academicPeriodId,
        CancellationToken cancellationToken);
}

public sealed class SchedulingClient(HttpClient httpClient) : ISchedulingClient
{
    public async Task<IReadOnlyList<ApprovedAcademicLoadDto>> GetApprovedAcademicLoadAsync(
        Guid academicPeriodId,
        CancellationToken cancellationToken)
    {
        var path = $"api/AcademicLoad/Approved/Me/{academicPeriodId}";

        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        using var response = await httpClient.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return [];
        }

        response.EnsureInternalSuccess(ServiceConfig.Scheduling);

        return await response.Content.ReadFromJsonAsync<IReadOnlyList<ApprovedAcademicLoadDto>>(cancellationToken) ?? [];
    }
}
