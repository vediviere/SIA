using SIA.SchedulingService.Application.Interfaces.DataStores;

namespace SIA.SchedulingService.Application.UseCases.Subjects;

public sealed class ApplySubjectCreatedUseCase
{
    private readonly ISubjectDataStore _dataStore;

    public ApplySubjectCreatedUseCase(ISubjectDataStore dataStore)
    {
        _dataStore = dataStore;
    }
    public async Task ExecuteAsync(Guid tenantId, Guid subjectId, int theoryHours, int practiceHours, int credits, bool status, DateTime occurredAtUtc, Guid eventId, string eventType, string sourceService, Guid correlationId, CancellationToken cancellationToken)
    {
        await _dataStore.UpsertWithInboxAsync(tenantId, subjectId, theoryHours, practiceHours, credits, status, occurredAtUtc, eventId, eventType, sourceService, correlationId, cancellationToken);
    }
}
