using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SIA.NotificationsService.Application.Interfaces.DataStores;
using SIA.NotificationsService.Application.Models.Notifications;
using SIA.NotificationsService.Domain.References;
using SIA.NotificationsService.Infrastructure.Persistence.Entities;

namespace SIA.NotificationsService.Infrastructure.Persistence.DataStores;

public sealed class PersonAccountReferenceStore : IPersonAccountReferenceStore
{
    private readonly NotificationsDbContext _dbContext;
    private readonly INotificationStore _notificationStore;

    public PersonAccountReferenceStore(
        NotificationsDbContext dbContext,
        INotificationStore notificationStore)
    {
        _dbContext = dbContext;
        _notificationStore = notificationStore;
    }

    public Task<bool> SaveAsync(
        PersonAccountReferenceEventData eventData,
        CancellationToken cancellationToken)
    {
        var executionStrategy = _dbContext.Database.CreateExecutionStrategy();
        var attempt = 0;
        return executionStrategy.ExecuteAsync(async () =>
        {
            if (attempt++ > 0)
            {
                _dbContext.ChangeTracker.Clear();
            }

            return await SaveWithExecutionStrategyAsync(eventData, cancellationToken);
        });
    }

    private async Task<bool> SaveWithExecutionStrategyAsync(
        PersonAccountReferenceEventData eventData,
        CancellationToken cancellationToken)
    {
        var initialStates = CaptureTrackedStates();
        await using var transaction = await BeginSerializableTransactionIfSqlServerAsync(cancellationToken);
        var inboxAlreadyProcessed = await _dbContext.InboxMessages.AsNoTracking()
            .AnyAsync(message => message.Id == eventData.EventId, cancellationToken);

        var reference = await _dbContext.PersonAccountReferences.FirstOrDefaultAsync(
            item => item.TenantId == eventData.TenantId
                && item.PersonId == eventData.PersonId,
            cancellationToken);

        if (!inboxAlreadyProcessed)
        {
            if (reference is null)
            {
                reference = new PersonAccountReference(
                    eventData.TenantId,
                    eventData.PersonId,
                    eventData.UserId,
                    eventData.IsActive,
                    eventData.OccurredAtUtc);

                await _dbContext.PersonAccountReferences.AddAsync(
                    reference,
                    cancellationToken);
            }
            else
            {
                reference.Apply(
                    eventData.UserId,
                    eventData.IsActive,
                    eventData.OccurredAtUtc);
            }

            var inboxMessage = new InboxMessage(
                eventData.EventId,
                eventData.EventType,
                eventData.SourceService,
                eventData.TenantId,
                eventData.CorrelationId);

            inboxMessage.MarkAsProcessed();

            await _dbContext.InboxMessages.AddAsync(
                inboxMessage,
                cancellationToken);
        }

        if (reference is not null)
        {
            await _notificationStore.ResolvePendingForPersonAsync(
                reference.TenantId,
                reference.PersonId,
                reference.UserId,
                reference.IsActive,
                cancellationToken);
        }

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return !inboxAlreadyProcessed;
        }
        catch (DbUpdateException exception)
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(CancellationToken.None);
            }

            DetachChangesFromFailedOperation(initialStates);
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }

            if (!IsUniqueConstraintViolation(exception))
            {
                throw;
            }

            if (!inboxAlreadyProcessed
                && await _dbContext.InboxMessages.AsNoTracking()
                    .AnyAsync(message => message.Id == eventData.EventId, cancellationToken))
            {
                return false;
            }

            throw;
        }
    }

    private async Task<IDbContextTransaction?> BeginSerializableTransactionIfSqlServerAsync(
        CancellationToken cancellationToken)
    {
        if (!_dbContext.Database.IsSqlServer())
        {
            return null;
        }

        return await _dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
    }

    private Dictionary<object, EntityState> CaptureTrackedStates()
    {
        return _dbContext.ChangeTracker.Entries()
            .ToDictionary(entry => entry.Entity, entry => entry.State, ReferenceEqualityComparer.Instance);
    }

    private void DetachChangesFromFailedOperation(IReadOnlyDictionary<object, EntityState> initialStates)
    {
        var entries = _dbContext.ChangeTracker.Entries().ToList();

        foreach (var entry in entries)
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified))
            {
                continue;
            }

            if (!initialStates.TryGetValue(entry.Entity, out var initialState)
                || (initialState == EntityState.Unchanged && entry.State == EntityState.Modified))
            {
                entry.State = EntityState.Detached;
            }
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
