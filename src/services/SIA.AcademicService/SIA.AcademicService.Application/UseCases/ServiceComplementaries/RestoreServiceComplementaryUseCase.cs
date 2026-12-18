using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Contracts.IntegrationEvents.ServiceComplementaries;

namespace SIA.AcademicService.Application.UseCases.ServiceComplementaries;

public sealed class RestoreServiceComplementaryUseCase
{
    private readonly IServiceComplementaryDataStore _dataStore;
    private readonly TimeProvider _timeProvider;

    public RestoreServiceComplementaryUseCase(IServiceComplementaryDataStore dataStore, TimeProvider timeProvider)
    {
        _dataStore = dataStore;
        _timeProvider = timeProvider;
    }

    public async Task ExecuteAsync(
        Guid tenantId,
        Guid serviceComplementaryId,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        var serviceComplementary = await _dataStore.GetServiceComplementaryByIdAsync(tenantId, serviceComplementaryId, cancellationToken);

        if (serviceComplementary is null)
        {
            throw new ServiceComplementaryNotFoundException(serviceComplementaryId);
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        serviceComplementary.Restore(now);

        var integrationEvent = new ServiceComplementaryRestoredIntegrationEvent
        {
            EventId = Guid.NewGuid(),
            CorrelationId = correlationId,
            OccurredAtUtc = now,
            TenantId = serviceComplementary.TenantId,
            ServiceComplementaryId = serviceComplementary.Id,
            Version = 1
        };

        await _dataStore.RestoreServiceComplementaryWithOutboxAsync(serviceComplementary, integrationEvent, cancellationToken);
    }
}
