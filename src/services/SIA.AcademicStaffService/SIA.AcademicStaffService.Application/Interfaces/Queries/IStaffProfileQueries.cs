using SIA.AcademicStaffService.Contracts.Responses.StaffProfiles;

namespace SIA.AcademicStaffService.Application.Interfaces.Queries;

public interface IStaffProfileQueries
{
    Task<StaffProfileResponse?> GetByUserIdAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken);
}
