using SIA.ReportingService.Application.Interfaces.DataStores;
using SIA.ReportingService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SIA.ReportingService.Tests.Common.Fakes;

public sealed class FakeApprovedAcademicLoadStore : IApprovedAcademicLoadStore
{
    private readonly List<ApprovedAcademicLoad> _items = [];

    public IReadOnlyList<ApprovedAcademicLoad> Items => _items;
    public int AddCalls { get; private set; }
    public int SaveChangesCalls { get; private set; }

    public Task<ApprovedAcademicLoad?> GetByLoadReferenceAsync(
      Guid tenantId,
      Guid academicLoadId,
      CancellationToken cancellationToken)
    {
        var match = _items.FirstOrDefault(item =>
          item.TenantId == tenantId &&
          item.AcademicLoadId == academicLoadId);

        return Task.FromResult(match);
    }

    public Task AddAsync(ApprovedAcademicLoad projection, CancellationToken cancellationToken)
    {
        AddCalls++;
        _items.Add(projection);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveChangesCalls++;
        return Task.CompletedTask;
    }
}