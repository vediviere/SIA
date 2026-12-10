using SIA.ReportingService.Domain.Entities;

namespace SIA.ReportingService.Application.Interfaces.DataStores;

public interface IApprovedAcademicLoadStore
{
    Task<ApprovedAcademicLoad?> GetByLoadReferenceAsync(Guid tenantId, Guid academicLoadId, CancellationToken cancellationToken);
    Task AddAsync(ApprovedAcademicLoad projection, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}