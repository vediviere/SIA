using Microsoft.EntityFrameworkCore;
using SIA.SchedulingService.Application.Interfaces.DataStores;
using SIA.SchedulingService.Infrastructure.Persistence.Contexts;
using SIA.SchedulingService.Infrastructure.Persistence.Entities;

namespace SIA.SchedulingService.Infrastructure.Persistence.DataStores;

public sealed class SubjectDataStore : ISubjectDataStore
{
    private readonly SchedulingDbContext _dbContext;

    public SubjectDataStore(SchedulingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<int?> GetCreditsAsync(Guid tenantId, Guid subjectId, CancellationToken cancellationToken)
    {
        return _dbContext.SubjectProjections.AsNoTracking()
          .Where(subject => subject.TenantId == tenantId && subject.SubjectId == subjectId && subject.Status).Select(subject => (int?)subject.Credits).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task UpsertWithInboxAsync(Guid tenantId, Guid subjectId, int theoryHours, int practiceHours, int credits, bool status, DateTime occurredAtUtc, Guid eventId, string eventType, string sourceService, Guid correlationId, CancellationToken cancellationToken)
    {
        var wasProcessed = await _dbContext.InboxMessages.AsNoTracking().AnyAsync(message => message.Id == eventId, cancellationToken);
        if (wasProcessed)
        {
            return;
        }
        var subject = await _dbContext.SubjectProjections.FirstOrDefaultAsync(subject => subject.TenantId == tenantId && subject.SubjectId == subjectId, cancellationToken);

        if (subject is null)
        {
            subject = new SubjectProjection
            {
                TenantId = tenantId,
                SubjectId = subjectId,
                TheoryHours = theoryHours,
                PracticeHours = practiceHours,
                Credits = credits,
                Status = status,
                LastOccurredAtUtc = occurredAtUtc
            };
            await _dbContext.SubjectProjections.AddAsync(subject, cancellationToken);
        }
        else if (occurredAtUtc > subject.LastOccurredAtUtc)
        {
            subject.TheoryHours = theoryHours;
            subject.PracticeHours = practiceHours;
            subject.Credits = credits;
            subject.Status = status;
            subject.LastOccurredAtUtc = occurredAtUtc;
        }

        var inboxMessage = new InboxMessage(eventId, eventType, sourceService, correlationId);
        inboxMessage.MarkAsProcessed();

        await _dbContext.InboxMessages.AddAsync(inboxMessage, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateStatusWithInboxAsync(Guid tenantId, Guid subjectId, bool status, DateTime occurredAtUtc, Guid eventId, string eventType, string sourceService, Guid correlationId, CancellationToken cancellationToken)
    {
        var wasProcessed = await _dbContext.InboxMessages.AsNoTracking().AnyAsync(message => message.Id == eventId, cancellationToken);
        if (wasProcessed)
        {
            return;
        }
        var subject = await _dbContext.SubjectProjections.FirstOrDefaultAsync(subject => subject.TenantId == tenantId && subject.SubjectId == subjectId, cancellationToken);

        if (subject is null)
        {
            throw new InvalidOperationException($"La materia {subjectId} no se encuentra en la copia local del tenant {tenantId}.");
        }

        if (occurredAtUtc > subject.LastOccurredAtUtc)
        {
            subject.Status = status;
            subject.LastOccurredAtUtc = occurredAtUtc;
        }

        var inboxMessage = new InboxMessage(eventId, eventType, sourceService, correlationId);
        inboxMessage.MarkAsProcessed();

        await _dbContext.InboxMessages.AddAsync(inboxMessage, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
