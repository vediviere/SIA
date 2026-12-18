using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Contracts.IntegrationEvents.StudyPlans;

namespace SIA.AcademicService.Application.UseCases.StudyPlans;

public sealed class RestoreStudyPlanUseCase
{
    private readonly IStudyPlanDataStore _dataStore;
    private readonly TimeProvider _timeProvider;

    public RestoreStudyPlanUseCase(IStudyPlanDataStore dataStore, TimeProvider timeProvider)
    {
        _dataStore = dataStore;
        _timeProvider = timeProvider;
    }

    public async Task ExecuteAsync(Guid tenantId, Guid id, Guid correlationId, CancellationToken cancellationToken)
    {
        var entity = await _dataStore.GetByIdAsync(tenantId, id, cancellationToken);
        if (entity is null)
        {
            throw new StudyPlanNotFoundException(id);
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        entity.Activate(now);

        var integrationEvent = new StudyPlanRestoredIntegrationEvent
        {
            EventId = Guid.NewGuid(),
            CorrelationId = correlationId,
            OccurredAtUtc = now,
            TenantId = entity.TenantId,
            StudyPlanId = entity.Id,
            ContractVersion = 1
        };

        await _dataStore.RestoreStudyPlanWithOutboxAsync(entity, integrationEvent, cancellationToken);
    }
}
