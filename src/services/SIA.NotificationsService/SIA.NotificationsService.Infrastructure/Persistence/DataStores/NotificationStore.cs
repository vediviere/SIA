using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SIA.NotificationsService.Application.Interfaces.DataStores;
using SIA.NotificationsService.Application.Models.Notifications;
using SIA.NotificationsService.Domain.References;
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

    public Task<bool> SaveAsync(NotificationEventData eventData, CancellationToken cancellationToken)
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
        NotificationEventData eventData,
        CancellationToken cancellationToken)
    {
        var initialStates = CaptureTrackedStates();
        await using var transaction = await BeginSerializableTransactionIfSqlServerAsync(cancellationToken);

        if (await WasProcessedAsync(eventData.EventId, cancellationToken))
        {
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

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
            eventData.Version,
            eventData.Message);

        var recipientUserId = await ResolveRecipientUserIdAsync(
            eventData.TenantId,
            eventData.DivisionHeadId,
            cancellationToken);

        if (recipientUserId.HasValue)
        {
            notificationRecord.MarkAsGenerated(recipientUserId.Value, DateTime.UtcNow);
        }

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

            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return true;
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

            if (await WasProcessedAsync(eventData.EventId, cancellationToken))
            {
                return false;
            }

            throw;
        }
    }

    public async Task ResolvePendingForDivisionHeadAsync(
        Guid tenantId,
        Guid divisionHeadId,
        Guid personId,
        CancellationToken cancellationToken)
    {
        var recipientUserId = await _dbContext.PersonAccountReferences
            .AsNoTracking()
            .Where(reference => reference.TenantId == tenantId
                && reference.PersonId == personId
                && reference.IsActive)
            .Select(reference => (Guid?)reference.UserId)
            .SingleOrDefaultAsync(cancellationToken);

        if (!recipientUserId.HasValue)
        {
            return;
        }

        await MarkMatchingPendingAsGeneratedAsync(
            tenantId,
            divisionHeadId,
            recipientUserId.Value,
            cancellationToken);
    }

    public async Task ResolvePendingForPersonAsync(
        Guid tenantId,
        Guid personId,
        Guid userId,
        bool isActive,
        CancellationToken cancellationToken)
    {
        if (!isActive)
        {
            return;
        }

        var pendingRecords = await (
                from record in _dbContext.NotificationRecords
                join reference in _dbContext.DivisionHeadReferences
                    on new { record.TenantId, record.DivisionHeadId }
                    equals new { reference.TenantId, reference.DivisionHeadId }
                where record.TenantId == tenantId
                    && record.GeneratedAtUtc == null
                    && record.RecipientUserId == null
                    && reference.TenantId == tenantId
                    && reference.PersonId == personId
                select record)
            .ToListAsync(cancellationToken);

        MarkAsGenerated(pendingRecords, userId);
    }

    private async Task<Guid?> ResolveRecipientUserIdAsync(
        Guid tenantId,
        Guid divisionHeadId,
        CancellationToken cancellationToken)
    {
        var personId = await _dbContext.DivisionHeadReferences
            .AsNoTracking()
            .Where(reference => reference.TenantId == tenantId
                && reference.DivisionHeadId == divisionHeadId)
            .Select(reference => (Guid?)reference.PersonId)
            .SingleOrDefaultAsync(cancellationToken);

        if (!personId.HasValue)
        {
            return null;
        }

        return await _dbContext.PersonAccountReferences
            .AsNoTracking()
            .Where(reference => reference.TenantId == tenantId
                && reference.PersonId == personId.Value
                && reference.IsActive)
            .Select(reference => (Guid?)reference.UserId)
            .SingleOrDefaultAsync(cancellationToken);
    }

    private async Task MarkMatchingPendingAsGeneratedAsync(
        Guid tenantId,
        Guid divisionHeadId,
        Guid recipientUserId,
        CancellationToken cancellationToken)
    {
        var pendingRecords = await _dbContext.NotificationRecords
            .Where(record => record.TenantId == tenantId
                && record.DivisionHeadId == divisionHeadId
                && record.RecipientUserId == null
                && record.GeneratedAtUtc == null)
            .ToListAsync(cancellationToken);

        MarkAsGenerated(pendingRecords, recipientUserId);
    }

    private static void MarkAsGenerated(
        IEnumerable<NotificationRecord> pendingRecords,
        Guid recipientUserId)
    {
        var generatedAtUtc = DateTime.UtcNow;

        foreach (var pendingRecord in pendingRecords)
        {
            pendingRecord.MarkAsGenerated(recipientUserId, generatedAtUtc);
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
