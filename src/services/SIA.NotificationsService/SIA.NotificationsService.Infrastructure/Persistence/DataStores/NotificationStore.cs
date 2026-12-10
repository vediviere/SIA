using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SIA.NotificationsService.Application.Interfaces.DataStores;
using SIA.NotificationsService.Application.Models.Notifications;
using SIA.NotificationsService.Infrastructure.Persistence;
using SIA.NotificationsService.Infrastructure.Persistence.Entities;

namespace SIA.NotificationsService.Infrastructure.Persistence.DataStores;

public sealed class NotificationStore : INotificationStore
{
    private readonly NotificationsDbContext _dbContext;

    public NotificationStore(NotificationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> WasProcessedAsync(Guid eventId, CancellationToken cancellationToken)
    {
        if (await _dbContext.InboxMessages
                .AsNoTracking()
                .AnyAsync(message => message.Id == eventId, cancellationToken))
        {
            return true;
        }

        return await _dbContext.NotificationRecords
            .AsNoTracking()
            .AnyAsync(record => record.SourceEventId == eventId, cancellationToken);
    }

    public async Task<bool> SaveAsync(NotificationEventData eventData, CancellationToken cancellationToken)
    {
        if (await WasProcessedAsync(eventData.EventId, cancellationToken))
        {
            return false;
        }

        var notificationRecord = new NotificationRecord(
            eventData.EventId,
            eventData.EventType,
            eventData.TenantId,
            eventData.CorrelationId,
            eventData.OccurredAtUtc,
            eventData.ProposalId,
            eventData.EducationalProgramId,
            eventData.AcademicPeriodId,
            eventData.DivisionHeadId,
            eventData.Version);

        var inboxMessage = new InboxMessage(
            eventData.EventId,
            eventData.EventType,
            eventData.SourceService,
            eventData.TenantId,
            eventData.CorrelationId);

        inboxMessage.MarkAsProcessed();

        await _dbContext.NotificationRecords.AddAsync(notificationRecord, cancellationToken);
        await _dbContext.InboxMessages.AddAsync(inboxMessage, cancellationToken);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception)
        {
            // SaveChanges may leave these failed Added entries tracked. Detach only this operation's records.
            _dbContext.Entry(notificationRecord).State = EntityState.Detached;
            _dbContext.Entry(inboxMessage).State = EntityState.Detached;

            if (!IsUniqueConstraintViolation(exception))
            {
                throw;
            }

            // A provider-specific unique violation is a duplicate only when this EventId now exists.
            if (await WasProcessedAsync(eventData.EventId, cancellationToken))
            {
                return false;
            }

            throw;
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException sqlException)
            {
                foreach (SqlError error in sqlException.Errors)
                {
                    if (error.Number is 2601 or 2627)
                    {
                        return true;
                    }
                }
            }

            if (current is SqliteException sqliteException
                && sqliteException.SqliteExtendedErrorCode is 1555 or 2067)
            {
                return true;
            }
        }

        return false;
    }
}
