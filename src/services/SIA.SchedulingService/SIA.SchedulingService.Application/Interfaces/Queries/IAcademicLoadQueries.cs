using SIA.SchedulingService.Domain.Entities.Academics;

namespace SIA.SchedulingService.Application.Interfaces.Queries;

public interface IAcademicLoadQueries
{
    Task<AcademicLoad?> GetByIdAsync(Guid tenantId, Guid academicLoadId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<AcademicLoad>> GetActiveByTeacherAndPeriodAsync(Guid tenantId, Guid teacherId, Guid academicPeriodId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<AcademicLoad>> GetAcademicLoadAprovatedByTeacherAsync(Guid tenantId, Guid teacherId, Guid academicPeriodId, CancellationToken cancellationToken);
}