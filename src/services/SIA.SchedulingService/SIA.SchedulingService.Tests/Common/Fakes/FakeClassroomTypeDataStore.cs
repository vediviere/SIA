using SIA.SchedulingService.Application.Interfaces.DataStores;
using SIA.SchedulingService.Contracts.IntegrationEvents.ClassroomTypes;
using SIA.SchedulingService.Domain.Entities.Facilities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SIA.SchedulingService.Tests.Common.Fakes;

public sealed class FakeClassroomTypeDataStore : IClassroomTypeDataStore
{
    private readonly ClassroomType? _existingType;

    public ClassroomType? AddedType { get; private set; }
    public ClassroomTypeCreatedIntegrationEvent? AddedEvent { get; private set; }
    public ClassroomType? UpdatedType { get; private set; }
    public ClassroomTypeUpdatedIntegrationEvent? UpdatedEvent { get; private set; }
    public ClassroomType? DeletedType { get; private set; }
    public ClassroomTypeDeletedIntegrationEvent? DeletedEvent { get; private set; }
    public ClassroomType? RestoredType { get; private set; }
    public ClassroomTypeRestoredIntegrationEvent? RestoredEvent { get; private set; }
    public bool NameExistsResult { get; set; }

    public FakeClassroomTypeDataStore(ClassroomType? existingType = null)
    {
        _existingType = existingType;
    }

    public Task<ClassroomType?> GetClassroomTypeByIdAsync(Guid tenantId, Guid classroomTypeId, CancellationToken cancellationToken)
    {
        if (_existingType is null || _existingType.TenantId != tenantId || _existingType.Id != classroomTypeId)
        {
            return Task.FromResult<ClassroomType?>(null);
        }
        return Task.FromResult<ClassroomType?>(_existingType);
    }

    public Task<bool> ClassroomTypeNameExistsAsync(Guid tenantId, string name, CancellationToken cancellationToken)
    {
        return Task.FromResult(NameExistsResult);
    }

    public Task AddClassroomTypeWithOutboxAsync(ClassroomType classroomType, ClassroomTypeCreatedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        AddedType = classroomType;
        AddedEvent = integrationEvent;
        return Task.CompletedTask;
    }

    public Task UpdateClassroomTypeWithOutboxAsync(ClassroomType classroomType, ClassroomTypeUpdatedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        UpdatedType = classroomType;
        UpdatedEvent = integrationEvent;
        return Task.CompletedTask;
    }

    public Task SoftDeleteClassroomTypeWithOutboxAsync(ClassroomType classroomType, ClassroomTypeDeletedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        DeletedType = classroomType;
        DeletedEvent = integrationEvent;
        return Task.CompletedTask;
    }

    public Task RestoreClassroomTypeWithOutboxAsync(ClassroomType classroomType, ClassroomTypeRestoredIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        RestoredType = classroomType;
        RestoredEvent = integrationEvent;
        return Task.CompletedTask;
    }
}
