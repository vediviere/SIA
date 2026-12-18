using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Contracts.IntegrationEvents.ServiceComplementaries;
using SIA.AcademicService.Contracts.Requests.ServiceComplementaries;
using SIA.AcademicService.Contracts.Responses.ServiceComplementaries;
using SIA.AcademicService.Domain.Entities;

namespace SIA.AcademicService.Application.UseCases.ServiceComplementaries;

public sealed class CreateServiceComplementaryUseCase
{
    private readonly IServiceComplementaryDataStore _dataStore;
    private readonly TimeProvider _timeProvider;

    public CreateServiceComplementaryUseCase(IServiceComplementaryDataStore dataStore, TimeProvider timeProvider)
    {
        _dataStore = dataStore;
        _timeProvider = timeProvider;
    }

    public async Task<CreateServiceComplementaryResponse> ExecuteAsync(
        Guid tenantId,
        CreateServiceComplementaryRequest request,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var serviceComplementary = new ServiceComplementary(
            tenantId,
            request.StudyPlanId,
            request.Type,
            request.Credit,
            now);

        var integrationEvent = new ServiceComplementaryCreatedIntegrationEvent
        {
            EventId = Guid.NewGuid(),
            CorrelationId = correlationId,
            OccurredAtUtc = now,
            TenantId = serviceComplementary.TenantId,
            ServiceComplementaryId = serviceComplementary.Id,
            StudyPlanId = serviceComplementary.StudyPlanId,
            Type = serviceComplementary.Type,
            Credit = serviceComplementary.Credit,
            Status = serviceComplementary.Status,
            Version = 1
        };

        await _dataStore.AddServiceComplementaryWithOutboxAsync(serviceComplementary, integrationEvent, cancellationToken);

        return new CreateServiceComplementaryResponse
        {
            Id = serviceComplementary.Id,
            TenantId = serviceComplementary.TenantId,
            StudyPlanId = serviceComplementary.StudyPlanId,
            Type = serviceComplementary.Type,
            Credit = serviceComplementary.Credit,
            Status = serviceComplementary.Status,
            CreatedAtUtc = serviceComplementary.CreatedAtUtc,
            CorrelationId = correlationId
        };
    }
}
