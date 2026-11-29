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
        var person = await _dbContext.Persons
                .AsNoTracking()
                .Where(person => person.TenantId == tenantId && person.UserId == userId)
                .Select(person => new
                {
                    person.Id,
                    person.UserId
                })
                .SingleOrDefaultAsync(cancellationToken);

        if (person is null)
        {
            return null;
        }

        var teacherId = await _dbContext.Teachers
                .AsNoTracking()
                .Where(teacher => teacher.TenantId == tenantId && teacher.PersonId == person.Id)
                .Select(teacher => (Guid?)teacher.Id)
                .SingleOrDefaultAsync(cancellationToken);

        var coordinatorId = await _dbContext.Coordinators
                .AsNoTracking()
                .Where(coordinator => coordinator.TenantId == tenantId && coordinator.PersonId == person.Id)
                .Select(coordinator => (Guid?)coordinator.Id)
                .SingleOrDefaultAsync(cancellationToken);

        var divisionHeadIds = await _dbContext.DivisionHeads
                .AsNoTracking()
                .Where(divisionHead => divisionHead.TenantId == tenantId && divisionHead.PersonId == person.Id)
                .Select(divisionHead => divisionHead.Id)
                .ToListAsync(cancellationToken);

        return new StaffProfileResponse
        {
            UserId = person.UserId!.Value,
            PersonId = person.Id,
            TeacherId = teacherId,
            CoordinatorId = coordinatorId,
            DivisionHeadIds = divisionHeadIds
        };
    }
}
