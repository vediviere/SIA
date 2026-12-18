using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Contracts.IntegrationEvents.StudyPlanSubjects;

namespace SIA.AcademicService.Application.UseCases.StudyPlanSubjects;

public sealed class RestoreStudyPlanSubjectUseCase
{
    private readonly IStudyPlanSubjectDataStore _dataStore;
    private readonly TimeProvider _timeProvider;

    public RestoreStudyPlanSubjectUseCase(IStudyPlanSubjectDataStore dataStore, TimeProvider timeProvider)
    {
        _dataStore = dataStore;
        _timeProvider = timeProvider;
    }

    public async Task ExecuteAsync(
        Guid tenantId,
        Guid studyPlanSubjectId,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        var studyPlanSubject = await _dataStore.GetStudyPlanSubjectByIdAsync(
            tenantId,
            studyPlanSubjectId,
            cancellationToken);

        if (studyPlanSubject is null)
        {
            throw new StudyPlanSubjectNotFoundException(studyPlanSubjectId);
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        studyPlanSubject.Restore(now);

        var integrationEvent = new StudyPlanSubjectRestoredIntegrationEvent
        {
            EventId = Guid.NewGuid(),
            CorrelationId = correlationId,
            OccurredAtUtc = now,
            TenantId = studyPlanSubject.TenantId,
            StudyPlanSubjectId = studyPlanSubject.Id,
            StudyPlanId = studyPlanSubject.StudyPlanId,
            SubjectId = studyPlanSubject.SubjectId,
            Status = studyPlanSubject.Status,
            Version = 1
        };

        await _dataStore.RestoreStudyPlanSubjectWithOutboxAsync(studyPlanSubject, integrationEvent, cancellationToken);
    }
}
