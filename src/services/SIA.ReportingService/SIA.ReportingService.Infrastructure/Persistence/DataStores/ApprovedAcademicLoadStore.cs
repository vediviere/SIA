using Microsoft.EntityFrameworkCore;
using SIA.ReportingService.Application.Interfaces.DataStores;
using SIA.ReportingService.Domain.Entities;
using SIA.ReportingService.Infrastructure.Persistence.Contexts;


namespace SIA.ReportingService.Infrastructure.Persistence.DataStores;

public sealed class ApprovedAcademicLoadStore : IApprovedAcademicLoadStore
{
    private readonly ReportingDbContext _dbContext;

    public ApprovedAcademicLoadStore(ReportingDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public Task<ApprovedAcademicLoad?> GetByLoadReferenceAsync(
      Guid tenantId,
      Guid academicLoadId,
      CancellationToken cancellationToken)
    {
        return _dbContext.ApprovedAcademicLoads
          .FirstOrDefaultAsync(
            load => load.TenantId == tenantId && load.AcademicLoadId == academicLoadId,
            cancellationToken);
    }

    public Task AddAsync(ApprovedAcademicLoad projection, CancellationToken cancellationToken)
    {
        return _dbContext.ApprovedAcademicLoads
          .AddAsync(projection, cancellationToken)
          .AsTask();
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}