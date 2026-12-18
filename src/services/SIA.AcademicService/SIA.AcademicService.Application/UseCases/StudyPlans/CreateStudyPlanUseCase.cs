using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Contracts.IntegrationEvents.StudyPlans;
using SIA.AcademicService.Contracts.Requests.StudyPlans;
using SIA.AcademicService.Contracts.Responses.StudyPlans;
using SIA.AcademicService.Domain.Entities;

namespace SIA.AcademicService.Application.UseCases.StudyPlans;

public sealed class CreateStudyPlanUseCase
{
    private readonly IStudyPlanDataStore _dataStore;
    private readonly TimeProvider _timeProvider;

    public CreateStudyPlanUseCase(IStudyPlanDataStore dataStore, TimeProvider timeProvider)
    {
        _dataStore = dataStore;
        _timeProvider = timeProvider;
    }

    public async Task<CreateStudyPlanResponse> ExecuteAsync(
        Guid tenantId,
        CreateStudyPlanRequest request,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        var normalizedCode = request.Code.Trim().ToUpperInvariant();

        var codeExists = await _dataStore.StudyPlanCodeExistsAsync(tenantId, normalizedCode, cancellationToken);
        if (codeExists)
        {
            throw new DuplicateStudyPlanCodeException(normalizedCode);
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var studyPlan = new StudyPlan(
            tenantId,
            request.EducationalProgramId,
            normalizedCode,
            request.Name,
            request.Version,
            request.EffectiveFrom,
            now);

        var integrationEvent = new StudyPlanCreatedIntegrationEvent
        {
            EventId = Guid.NewGuid(),
            CorrelationId = correlationId,
            OccurredAtUtc = now,
            TenantId = studyPlan.TenantId,
            StudyPlanId = studyPlan.Id,
            EducationalProgramId = studyPlan.EducationalProgramId,
            Code = studyPlan.Code,
            Name = studyPlan.Name,
            Version = studyPlan.Version,
            EffectiveFrom = studyPlan.EffectiveFrom,
            Status = studyPlan.Status,
            ContractVersion = 1
        };

        await _dataStore.AddStudyPlanWithOutboxAsync(studyPlan, integrationEvent, cancellationToken);

        return new CreateStudyPlanResponse
        {
            Id = studyPlan.Id,
            TenantId = studyPlan.TenantId,
            EducationalProgramId = studyPlan.EducationalProgramId,
            Code = studyPlan.Code,
            Name = studyPlan.Name,
            Version = studyPlan.Version,
            EffectiveFrom = studyPlan.EffectiveFrom,
            Status = studyPlan.Status,
            CreatedAtUtc = studyPlan.CreatedAtUtc
        };
    }
}
