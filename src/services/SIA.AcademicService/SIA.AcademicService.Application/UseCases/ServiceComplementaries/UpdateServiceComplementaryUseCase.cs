using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Contracts.IntegrationEvents.ServiceComplementaries;
using SIA.AcademicService.Contracts.Requests.ServiceComplementaries;
using SIA.AcademicService.Contracts.Responses.ServiceComplementaries;

namespace SIA.AcademicService.Application.UseCases.ServiceComplementaries;

public sealed class UpdateServiceComplementaryUseCase
{
    private readonly IServiceComplementaryDataStore _dataStore;
    private readonly TimeProvider _timeProvider;

    public UpdateServiceComplementaryUseCase(IServiceComplementaryDataStore dataStore, TimeProvider timeProvider)
    {
        _dataStore = dataStore;
        _timeProvider = timeProvider;
    }

    public async Task<UpdateServiceComplementaryResponse> ExecuteAsync(
        Guid tenantId,
        Guid serviceComplementaryId,
        UpdateServiceComplementaryRequest request,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        var serviceComplementary = await _dataStore.GetServiceComplementaryByIdAsync(
            tenantId,
            serviceComplementaryId,
            cancellationToken);

        if (serviceComplementary is null)
        {
            throw new ServiceComplementaryNotFoundException(serviceComplementaryId);
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        serviceComplementary.Update(request.Type, request.Credit, now);

        var integrationEvent = new ServiceComplementaryUpdatedIntegrationEvent
        {
            EventId = Guid.NewGuid(),
            CorrelationId = correlationId,
            OccurredAtUtc = now,
            TenantId = serviceComplementary.TenantId,
            ServiceComplementaryId = serviceComplementary.Id,
            Type = serviceComplementary.Type,
            Credit = serviceComplementary.Credit,
            Status = serviceComplementary.Status,
            Version = 1
        };

        await _dataStore.UpdateServiceComplementaryWithOutboxAsync(serviceComplementary, integrationEvent, cancellationToken);

        return new UpdateServiceComplementaryResponse
        {
            Id = serviceComplementary.Id,
            Type = serviceComplementary.Type,
            Credit = serviceComplementary.Credit,
            UpdatedAtUtc = serviceComplementary.UpdatedAtUtc,
            CorrelationId = correlationId
        };
    }
}
