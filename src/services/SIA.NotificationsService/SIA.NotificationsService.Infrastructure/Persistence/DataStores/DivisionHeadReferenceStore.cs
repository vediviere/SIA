using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SIA.NotificationsService.Application.Interfaces.DataStores;
using SIA.NotificationsService.Application.Models.Notifications;
using SIA.NotificationsService.Domain.References;
using SIA.NotificationsService.Infrastructure.Persistence.Entities;

namespace SIA.NotificationsService.Infrastructure.Persistence.DataStores;

public sealed class DivisionHeadReferenceStore : IDivisionHeadReferenceStore
{
    private readonly NotificationsDbContext _dbContext;

    public DivisionHeadReferenceStore(NotificationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> SaveAsync(DivisionHeadReferenceEventData eventData, CancellationToken cancellationToken)
    {
        if (await _dbContext.InboxMessages.AsNoTracking().AnyAsync(message => message.Id == eventData.EventId, cancellationToken))
        {
            return false;
        }

        var reference = await _dbContext.DivisionHeadReferences.FirstOrDefaultAsync(
            item => item.TenantId == eventData.TenantId && item.DivisionHeadId == eventData.DivisionHeadId,
            cancellationToken);

        if (reference is null)
        {
            reference = new DivisionHeadReference(
                eventData.TenantId,
                eventData.DivisionHeadId,
                eventData.PersonId,
                eventData.OccurredAtUtc);
            await _dbContext.DivisionHeadReferences.AddAsync(reference, cancellationToken);
        }
        else
        {
            reference.Apply(eventData.PersonId, eventData.OccurredAtUtc);
        }

        var inboxMessage = new InboxMessage(
            eventData.EventId,
            eventData.EventType,
            eventData.SourceService,
            eventData.TenantId,
            eventData.CorrelationId);
        inboxMessage.MarkAsProcessed();
        await _dbContext.InboxMessages.AddAsync(inboxMessage, cancellationToken);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception)
        {
            _dbContext.Entry(inboxMessage).State = EntityState.Detached;
            _dbContext.Entry(reference).State = EntityState.Detached;

            if (!IsUniqueConstraintViolation(exception))
            {
                throw;
            }

            if (await _dbContext.InboxMessages.AsNoTracking().AnyAsync(message => message.Id == eventData.EventId, cancellationToken))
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
            if (current is SqlException sqlException
                && sqlException.Errors.Cast<SqlError>().Any(error => error.Number is 2601 or 2627))
            {
                return true;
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
