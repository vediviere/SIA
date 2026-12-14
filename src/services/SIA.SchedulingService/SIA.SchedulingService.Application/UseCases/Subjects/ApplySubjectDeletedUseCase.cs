using SIA.SchedulingService.Application.Interfaces.DataStores;

namespace SIA.SchedulingService.Application.UseCases.Subjects;

public sealed class ApplySubjectDeletedUseCase
{
    private readonly ISubjectDataStore _dataStore;

    public ApplySubjectDeletedUseCase(ISubjectDataStore dataStore)
    {
        _dataStore = dataStore;
    }
    public async Task ExecuteAsync(Guid tenantId, Guid subjectId, DateTime occurredAtUtc, Guid eventId, string eventType, string sourceService, Guid correlationId, CancellationToken cancellationToken)
    {
        await _dataStore.UpdateStatusWithInboxAsync(tenantId, subjectId, false, occurredAtUtc, eventId, eventType, sourceService, correlationId, cancellationToken);
    }
}
