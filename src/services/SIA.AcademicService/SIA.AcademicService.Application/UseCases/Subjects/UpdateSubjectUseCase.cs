using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Contracts.IntegrationEvents.Subjects;
using SIA.AcademicService.Contracts.Requests.Subjects;
using SIA.AcademicService.Contracts.Responses.Subjects;

namespace SIA.AcademicService.Application.UseCases.Subjects;

public sealed class UpdateSubjectUseCase
{
    private readonly ISubjectDataStore _subjectDataStore;
    private readonly TimeProvider _timeProvider;

    public UpdateSubjectUseCase(ISubjectDataStore subjectDataStore, TimeProvider timeProvider)
    {
        _subjectDataStore = subjectDataStore;
        _timeProvider = timeProvider;
    }

    public async Task<UpdateSubjectResponse> ExecuteAsync(
        Guid tenantId,
        Guid subjectId,
        UpdateSubjectRequest request,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        var subject = await _subjectDataStore.GetSubjectByIdAsync(tenantId, subjectId, cancellationToken);

        if (subject is null)
        {
            throw new SubjectNotFoundException(subjectId);
        }

        var normalizedCode = request.Code.Trim().ToUpperInvariant();

        if (subject.Code != normalizedCode)
        {
            var codeExists = await _subjectDataStore.SubjectCodeExistsAsync(tenantId, normalizedCode, cancellationToken);

            if (codeExists)
            {
                throw new DuplicateSubjectCodeException(normalizedCode);
            }
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;

        subject.Update(
            normalizedCode,
            request.Name,
            request.Semester,
            request.TheoryHours,
            request.PracticeHours,
            request.Credits,
            now);

        var integrationEvent = new SubjectUpdatedIntegrationEvent
        {
            EventId = Guid.NewGuid(),
            CorrelationId = correlationId,
            OccurredAtUtc = now,
            TenantId = subject.TenantId,
            SubjectId = subject.Id,
            Code = subject.Code,
            Name = subject.Name,
            Semester = subject.Semester,
            TheoryHours = subject.TheoryHours,
            PracticeHours = subject.PracticeHours,
            Credits = subject.Credits,
            Status = subject.Status,
            Version = 1
        };

        await _subjectDataStore.UpdateSubjectWithOutboxAsync(subject, integrationEvent, cancellationToken);

        return new UpdateSubjectResponse
        {
            Id = subject.Id,
            TenantId = subject.TenantId,
            Code = subject.Code,
            Name = subject.Name,
            Semester = subject.Semester,
            TheoryHours = subject.TheoryHours,
            PracticeHours = subject.PracticeHours,
            Credits = subject.Credits,
            Status = subject.Status,
            UpdatedAtUtc = subject.UpdatedAtUtc,
            CorrelationId = correlationId
        };
    }
}
