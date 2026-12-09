using Microsoft.EntityFrameworkCore;
using SIA.AcademicStaffService.Application.Interfaces.Queries;
using SIA.AcademicStaffService.Contracts.Responses.StaffProfiles;
using SIA.AcademicStaffService.Infrastructure.Persistence.Contexts;

namespace SIA.AcademicStaffService.Infrastructure.Persistence.Queries;

public sealed class StaffProfileQueries : IStaffProfileQueries
{
    private readonly AcademicStaffDbContext _dbContext;

    public StaffProfileQueries(AcademicStaffDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<StaffProfileResponse?> GetByUserIdAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken)
    {
        var personId = await _dbContext.Persons
            .AsNoTracking()
            .Where(person => person.TenantId == tenantId && person.UserId == userId && person.Status)
            .Select(person => (Guid?)person.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (personId is null)
        {
            return null;
        }

        var teacherId = await _dbContext.Teachers
            .AsNoTracking()
            .Where(teacher => teacher.TenantId == tenantId && teacher.PersonId == personId && teacher.Status)
            .Select(teacher => (Guid?)teacher.Id)
            .SingleOrDefaultAsync(cancellationToken);

        var coordinatorId = await _dbContext.Coordinators
            .AsNoTracking()
            .Where(coordinator => coordinator.TenantId == tenantId && coordinator.PersonId == personId && coordinator.Status)
            .Select(coordinator => (Guid?)coordinator.Id)
            .SingleOrDefaultAsync(cancellationToken);

        var divisionHeadIds = await _dbContext.DivisionHeads
            .AsNoTracking()
            .Where(divisionHead => divisionHead.TenantId == tenantId && divisionHead.PersonId == personId && divisionHead.Status)
            .Select(divisionHead => divisionHead.Id)
            .ToListAsync(cancellationToken);

        return new StaffProfileResponse
        {
            UserId = userId,
            PersonId = personId.Value,
            TeacherId = teacherId,
            CoordinatorId = coordinatorId,
            DivisionHeadIds = divisionHeadIds
        };
    }
}
