using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Contracts.IntegrationEvents.EducationalPrograms;

namespace SIA.AcademicService.Application.UseCases.EducationalProgramsUseCase;

public sealed class RestoreEducationalProgramsUseCase
{
    private readonly IEducationalProgramDataStore _dataStore;
    private readonly TimeProvider _timeProvider;

    public RestoreEducationalProgramsUseCase(IEducationalProgramDataStore dataStore, TimeProvider timeProvider)
    {
        _dataStore = dataStore;
        _timeProvider = timeProvider;
    }

    public async Task ExecuteAsync(Guid tenantId, Guid id, Guid correlationId, CancellationToken cancellationToken)
    {
        var entity = await _dataStore.GetByIdAsync(tenantId, id, cancellationToken);

        if (entity is null)
        {
            throw new EducationalProgramNotFoundException(id);
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        entity.Activate(now);

        var integrationEvent = new EducationalProgramRestoredIntegrationEvent
        {
            EventId = Guid.NewGuid(),
            CorrelationId = correlationId,
            OccurredAtUtc = now,
            TenantId = entity.TenantId,
            EducationalProgramId = entity.Id,
            Version = 1
        };

        await _dataStore.RestoreEducationalProgramWithOutboxAsync(entity, integrationEvent, cancellationToken);
    }
}
