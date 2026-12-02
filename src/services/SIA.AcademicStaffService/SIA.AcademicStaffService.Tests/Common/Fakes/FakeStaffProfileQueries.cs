using SIA.AcademicStaffService.Application.Interfaces.Queries;
using SIA.AcademicStaffService.Contracts.Responses.StaffProfiles;

namespace SIA.AcademicStaffService.Tests.Common.Fakes;

public sealed class FakeStaffProfileQueries : IStaffProfileQueries
{
    private readonly Dictionary<(Guid TenantId, Guid UserId), StaffProfileResponse> _profiles = [];

    public int CallCount { get; private set; }

    public void AddProfile(Guid tenantId, StaffProfileResponse profile)
    {
        _profiles[(tenantId, profile.UserId)] = profile;
    }

    public Task<StaffProfileResponse?> GetByUserIdAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken)
    {
        CallCount++;

        return Task.FromResult(_profiles.GetValueOrDefault((tenantId, userId)));
    }
}
