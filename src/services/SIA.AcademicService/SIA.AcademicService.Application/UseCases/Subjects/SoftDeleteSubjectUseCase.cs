using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Contracts.IntegrationEvents.Subjects;

namespace SIA.AcademicService.Application.UseCases.Subjects;

public sealed class SoftDeleteSubjectUseCase
{
    private readonly ISubjectDataStore _subjectDataStore;
    private readonly TimeProvider _timeProvider;

    public SoftDeleteSubjectUseCase(ISubjectDataStore subjectDataStore, TimeProvider timeProvider)
    {
        _subjectDataStore = subjectDataStore;
        _timeProvider = timeProvider;
    }

    public async Task ExecuteAsync(
        Guid tenantId,
        Guid subjectId,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        var subject = await _subjectDataStore.GetSubjectByIdAsync(tenantId, subjectId, cancellationToken);

        if (subject is null)
        {
            throw new SubjectNotFoundException(subjectId);
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        subject.SoftDelete(now);

        var integrationEvent = new SubjectDeletedIntegrationEvent
        {
            EventId = Guid.NewGuid(),
            CorrelationId = correlationId,
            OccurredAtUtc = now,
            TenantId = subject.TenantId,
            SubjectId = subject.Id,
            Version = 1
        };

        await _subjectDataStore.SoftDeleteSubjectWithOutboxAsync(subject, integrationEvent, cancellationToken);
    }
}
