using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Contracts.IntegrationEvents.StudyPlans;
using SIA.AcademicService.Contracts.Requests.StudyPlans;
using SIA.AcademicService.Contracts.Responses.StudyPlans;

namespace SIA.AcademicService.Application.UseCases.StudyPlans;

public sealed class UpdateStudyPlanUseCase
{
    private readonly IStudyPlanDataStore _dataStore;
    private readonly TimeProvider _timeProvider;

    public UpdateStudyPlanUseCase(IStudyPlanDataStore dataStore, TimeProvider timeProvider)
    {
        _dataStore = dataStore;
        _timeProvider = timeProvider;
    }

    public async Task<UpdateStudyPlanResponse> ExecuteAsync(
        Guid tenantId, Guid id, UpdateStudyPlanRequest request, Guid correlationId, CancellationToken cancellationToken)
    {
        var entity = await _dataStore.GetByIdAsync(tenantId, id, cancellationToken);
        if (entity is null)
        {
            throw new StudyPlanNotFoundException(id);
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        entity.UpdateDetails(request.Code, request.Name, request.Version, request.EffectiveFrom, now);

        var integrationEvent = new StudyPlanUpdatedIntegrationEvent
        {
            EventId = Guid.NewGuid(),
            CorrelationId = correlationId,
            OccurredAtUtc = now,
            TenantId = entity.TenantId,
            StudyPlanId = entity.Id,
            EducationalProgramId = entity.EducationalProgramId,
            Code = entity.Code,
            Name = entity.Name,
            Version = entity.Version,
            EffectiveFrom = entity.EffectiveFrom,
            Status = entity.Status,
            ContractVersion = 1
        };

        await _dataStore.UpdateStudyPlanWithOutboxAsync(entity, integrationEvent, cancellationToken);

        return new UpdateStudyPlanResponse
        {
            Id = entity.Id,
            TenantId = entity.TenantId,
            EducationalProgramId = entity.EducationalProgramId,
            Code = entity.Code,
            Name = entity.Name,
            Version = entity.Version,
            EffectiveFrom = entity.EffectiveFrom,
            Status = entity.Status,
            UpdatedAtUtc = entity.UpdatedAtUtc ?? now
        };
    }
}
