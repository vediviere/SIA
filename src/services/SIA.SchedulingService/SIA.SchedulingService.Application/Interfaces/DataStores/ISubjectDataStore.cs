namespace SIA.SchedulingService.Application.Interfaces.DataStores;

public interface ISubjectDataStore
{
  Task<int?> GetCreditsAsync(Guid tenantId, Guid subjectId, CancellationToken cancellationToken);
  Task UpsertWithInboxAsync(Guid tenantId, Guid subjectId, int theoryHours, int practiceHours, int credits, bool status, DateTime occurredAtUtc, Guid eventId, string eventType, string sourceService, Guid correlationId, CancellationToken cancellationToken);
  Task UpdateStatusWithInboxAsync(Guid tenantId, Guid subjectId, bool status, DateTime occurredAtUtc, Guid eventId, string eventType, string sourceService, Guid correlationId, CancellationToken cancellationToken);
}
