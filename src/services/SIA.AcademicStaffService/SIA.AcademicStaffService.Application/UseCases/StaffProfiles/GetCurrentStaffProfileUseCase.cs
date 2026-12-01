using SIA.AcademicStaffService.Application.Common.Exceptions;
using SIA.AcademicStaffService.Application.Interfaces.Queries;
using SIA.AcademicStaffService.Contracts.Responses.StaffProfiles;

namespace SIA.AcademicStaffService.Application.UseCases.StaffProfiles;

public sealed class GetCurrentStaffProfileUseCase
{
    private readonly IStaffProfileQueries _queries;

    public GetCurrentStaffProfileUseCase(IStaffProfileQueries queries)
    {
        _queries = queries;
    }

    public async Task<StaffProfileResponse> ExecuteAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("El tenant es obligatorio.", nameof(tenantId));
        }

        if (userId == Guid.Empty)
        {
            throw new ArgumentException("El usuario es obligatorio.", nameof(userId));
        }

        var profile = await _queries.GetByUserIdAsync(tenantId, userId, cancellationToken);

        return profile ?? throw new StaffProfileNotFoundException();
    }
}
