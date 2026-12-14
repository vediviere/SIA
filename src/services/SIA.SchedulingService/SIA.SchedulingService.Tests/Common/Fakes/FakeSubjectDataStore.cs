using SIA.SchedulingService.Application.Interfaces.DataStores;

namespace SIA.SchedulingService.Tests.Common.Fakes;

public sealed class FakeSubjectDataStore : ISubjectDataStore
{
    public Guid TenantId { get; set; }
    public Guid SubjectId { get; set; }
    public int? Credits { get; set; }
    public bool Status { get; set; } = true;

    public Task<int?> GetCreditsAsync(Guid tenantId, Guid subjectId, CancellationToken cancellationToken)
    {
        if (TenantId != tenantId || SubjectId != subjectId || !Status)
        {
            return Task.FromResult<int?>(null);
        }

        return Task.FromResult(Credits);
    }
    public Task UpsertWithInboxAsync(Guid tenantId, Guid subjectId, int theoryHours, int practiceHours, int credits, bool status, DateTime occurredAtUtc, Guid eventId, string eventType, string sourceService, Guid correlationId, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
    public Task UpdateStatusWithInboxAsync(Guid tenantId, Guid subjectId, bool status, DateTime occurredAtUtc, Guid eventId, string eventType, string sourceService, Guid correlationId, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}
