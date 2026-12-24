using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SIA.NotificationsService.Application.Interfaces.DataStores;
using SIA.NotificationsService.Application.Models.Notifications;
using SIA.NotificationsService.Infrastructure.Persistence;
using SIA.NotificationsService.Infrastructure.Persistence.DataStores;
using SIA.NotificationsService.Infrastructure.Persistence.Entities;
using SIA.SchedulingService.Contracts.IntegrationEvents;

namespace SIA.NotificationsService.Tests.Infrastructure.Persistence.DataStores;

public sealed class NotificationStoreTests
{
    [Fact]
    public async Task SaveAsync_WithNewEvent_ShouldPersistNotificationAndProcessedInbox()
    {
        await using var connection = await OpenConnectionAsync();
        var options = CreateOptions(connection);
        await using var dbContext = new NotificationsDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var eventData = BuildEventData();
        var store = new NotificationStore(dbContext);

        var result = await store.SaveAsync(eventData, CancellationToken.None);

        var record = Assert.Single(await dbContext.NotificationRecords.AsNoTracking().ToListAsync());
        var inbox = Assert.Single(await dbContext.InboxMessages.AsNoTracking().ToListAsync());

        Assert.True(result);
        Assert.Equal(eventData.EventId, record.SourceEventId);
        Assert.Equal(eventData.EventId, inbox.Id);
        Assert.Equal(eventData.TenantId, record.TenantId);
        Assert.Equal(eventData.TenantId, inbox.TenantId);
        Assert.Equal(eventData.CorrelationId, record.CorrelationId);
        Assert.Equal(eventData.CorrelationId, inbox.CorrelationId);
        Assert.Equal(eventData.EventType, record.SourceEventType);
        Assert.Equal(eventData.EventType, inbox.EventType);
        Assert.Equal(eventData.OccurredAtUtc, record.OccurredAtUtc);
        Assert.Equal(eventData.ProposalId, record.ProposalId);
        Assert.Equal(eventData.EducationalProgramId, record.EducationalProgramId);
        Assert.Equal(eventData.AcademicPeriodId, record.AcademicPeriodId);
        Assert.Equal(eventData.DivisionHeadId, record.DivisionHeadId);
        Assert.Equal(eventData.Version, record.Version);
        Assert.Equal(eventData.Message, record.Message);
        Assert.True(record.IsPending);
        Assert.Null(record.RecipientUserId);
        Assert.Null(record.GeneratedAtUtc);
        Assert.NotEqual(default, record.ReceivedAtUtc);
        Assert.NotNull(inbox.ProcessedAtUtc);
        Assert.Equal(0, inbox.RetryCount);
    }

    [Fact]
    public async Task WasProcessedAsync_WithPersistedEvent_ShouldReturnTrue()
    {
        await using var connection = await OpenConnectionAsync();
        var options = CreateOptions(connection);
        await using var dbContext = new NotificationsDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var eventData = BuildEventData();
        var store = new NotificationStore(dbContext);
        await store.SaveAsync(eventData, CancellationToken.None);

        Assert.True(await store.WasProcessedAsync(eventData.EventId, CancellationToken.None));
    }

    [Fact]
    public async Task WasProcessedAsync_WithUnknownEvent_ShouldReturnFalse()
    {
        await using var connection = await OpenConnectionAsync();
        var options = CreateOptions(connection);
        await using var dbContext = new NotificationsDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();
        var store = new NotificationStore(dbContext);

        Assert.False(await store.WasProcessedAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task SaveAsync_WithDuplicateEvent_ShouldReturnFalseWithoutCreatingDuplicates()
    {
        await using var connection = await OpenConnectionAsync();
        var options = CreateOptions(connection);
        await using var dbContext = new NotificationsDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var eventData = BuildEventData();
        var store = new NotificationStore(dbContext);

        Assert.True(await store.SaveAsync(eventData, CancellationToken.None));
        Assert.False(await store.SaveAsync(eventData, CancellationToken.None));
        Assert.Equal(1, await dbContext.NotificationRecords.CountAsync());
        Assert.Equal(1, await dbContext.InboxMessages.CountAsync());
    }

    [Fact]
    public async Task SaveAsync_WhenInboxInsertFails_ShouldNotPersistEitherRecord()
    {
        await using var connection = await OpenConnectionAsync();
        var options = CreateOptions(connection);
        await using var dbContext = new NotificationsDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();
        await dbContext.Database.ExecuteSqlRawAsync(
            """
            CREATE TRIGGER FailInboxInsert
            BEFORE INSERT ON InboxMessages
            BEGIN
                SELECT RAISE(ABORT, 'Inbox insert rejected for atomicity test');
            END;
            """);

        var store = new NotificationStore(dbContext);

        await Assert.ThrowsAsync<DbUpdateException>(
            () => store.SaveAsync(BuildEventData(), CancellationToken.None));

        Assert.Empty(dbContext.ChangeTracker.Entries());
        Assert.Equal(0, await dbContext.NotificationRecords.AsNoTracking().CountAsync());
        Assert.Equal(0, await dbContext.InboxMessages.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task SaveAsync_WhenAnotherWriterPersistsSameEventBeforeCommit_ShouldReturnFalseAndClearTracker()
    {
        var connectionString = $"Data Source=notifications-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        await using var keeperConnection = new SqliteConnection(connectionString);
        await keeperConnection.OpenAsync();

        var baseOptions = new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseSqlite(connectionString)
            .Options;
        await using (var setupContext = new NotificationsDbContext(baseOptions))
        {
            await setupContext.Database.EnsureCreatedAsync();
        }

        var eventData = BuildEventData();
        var raceInterceptor = new ConcurrentEventInsertInterceptor(baseOptions, eventData);
        var competingOptions = new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseSqlite(connectionString)
            .AddInterceptors(raceInterceptor)
            .Options;

        await using var dbContext = new NotificationsDbContext(competingOptions);
        var store = new NotificationStore(dbContext);

        var result = await store.SaveAsync(eventData, CancellationToken.None);

        Assert.False(result);
        Assert.Empty(dbContext.ChangeTracker.Entries());

        await using var verificationContext = new NotificationsDbContext(baseOptions);
        Assert.Equal(1, await verificationContext.NotificationRecords.CountAsync());
        Assert.Equal(1, await verificationContext.InboxMessages.CountAsync());
    }

    [Fact]
    public async Task WasProcessedAsync_WithCancelledToken_ShouldThrowOperationCanceledException()
    {
        await using var connection = await OpenConnectionAsync();
        var options = CreateOptions(connection);
        await using var dbContext = new NotificationsDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();
        var store = new NotificationStore(dbContext);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => store.WasProcessedAsync(Guid.NewGuid(), cancellationTokenSource.Token));
    }

    [Fact]
    public async Task SaveAsync_WhenTokenIsCancelledDuringSave_ShouldPropagateCancellation()
    {
        await using var connection = await OpenConnectionAsync();
        using var cancellationTokenSource = new CancellationTokenSource();
        var options = new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseSqlite(connection)
            .AddInterceptors(new CancelSaveInterceptor(cancellationTokenSource))
            .Options;
        await using var dbContext = new NotificationsDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();
        var store = new NotificationStore(dbContext);


        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => store.SaveAsync(BuildEventData(), cancellationTokenSource.Token));

        var trackedEntries = dbContext.ChangeTracker.Entries().ToList();

        Assert.Equal(2, trackedEntries.Count);

        Assert.All(
            trackedEntries,
            entry => Assert.Equal(EntityState.Added, entry.State));

    }

    private static async Task<SqliteConnection> OpenConnectionAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        return connection;
    }

    private static DbContextOptions<NotificationsDbContext> CreateOptions(SqliteConnection connection)
    {
        return new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseSqlite(connection)
            .Options;
    }

    private static NotificationEventData BuildEventData()
    {
        return new NotificationEventData(
            Guid.NewGuid(),
            SchedulingIntegrationEventTypes.AcademicLoadApprovedV1,
            "SIA.SchedulingService",
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            1,
            "La carga académica fue aprobada y está disponible para iniciar la generación de horarios.");
    }

    private sealed class ConcurrentEventInsertInterceptor : SaveChangesInterceptor
    {
        private readonly DbContextOptions<NotificationsDbContext> _winnerOptions;
        private readonly NotificationEventData _eventData;
        private int _hasInserted;

        public ConcurrentEventInsertInterceptor(
            DbContextOptions<NotificationsDbContext> winnerOptions,
            NotificationEventData eventData)
        {
            _winnerOptions = winnerOptions;
            _eventData = eventData;
        }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (Interlocked.Exchange(ref _hasInserted, 1) == 0)
            {
                await using var winnerContext = new NotificationsDbContext(_winnerOptions);
                var winnerStore = new NotificationStore(winnerContext);
                Assert.True(await winnerStore.SaveAsync(_eventData, cancellationToken));
            }

            return result;
        }
    }

    private sealed class CancelSaveInterceptor : SaveChangesInterceptor
    {
        private readonly CancellationTokenSource _cancellationTokenSource;

        public CancelSaveInterceptor(CancellationTokenSource cancellationTokenSource)
        {
            _cancellationTokenSource = cancellationTokenSource;
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            _cancellationTokenSource.Cancel();
            return ValueTask.FromResult(result);
        }
    }


    [Fact]
    public async Task WasProcessedAsync_WithInboxMessageOnly_ShouldReturnTrue()
    {
        // Arrange
        await using var connection = await OpenConnectionAsync();
        var options = CreateOptions(connection);
        await using var dbContext = new NotificationsDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var eventData = BuildEventData();

        var inboxMessage = new InboxMessage(
            eventData.EventId,
            eventData.EventType,
            eventData.SourceService,
            eventData.TenantId,
            eventData.CorrelationId);

        dbContext.InboxMessages.Add(inboxMessage);
        await dbContext.SaveChangesAsync();

        var store = new NotificationStore(dbContext);

        // Act
        var result = await store.WasProcessedAsync(
            eventData.EventId,
            CancellationToken.None);

        // Assert
        Assert.True(result);
        Assert.Empty(await dbContext.NotificationRecords.ToListAsync());
    }


    [Fact]
    public async Task WasProcessedAsync_WithNotificationRecordOnly_ShouldReturnTrue()
    {
        // Arrange
        await using var connection = await OpenConnectionAsync();
        var options = CreateOptions(connection);
        await using var dbContext = new NotificationsDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var eventData = BuildEventData();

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

        dbContext.NotificationRecords.Add(notificationRecord);
        await dbContext.SaveChangesAsync();

        var store = new NotificationStore(dbContext);

        // Act
        var result = await store.WasProcessedAsync(
            eventData.EventId,
            CancellationToken.None);

        // Assert
        Assert.True(result);
        Assert.Empty(await dbContext.InboxMessages.ToListAsync());
    }


    [Fact]
    public async Task SaveAsync_WhenUniqueConstraintViolationIsNotEventDuplicate_ShouldRethrow()
    {
        // Arrange
        await using var connection = await OpenConnectionAsync();
        var options = CreateOptions(connection);
        await using var dbContext = new NotificationsDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        await dbContext.Database.ExecuteSqlRawAsync(
            """
        CREATE UNIQUE INDEX IX_NotificationRecords_SourceEventType_Test
        ON NotificationRecords (SourceEventType);
        """);

        var existingEventData = BuildEventData();

        var existingRecord = new NotificationRecord(
            existingEventData.EventId,
            existingEventData.EventType,
            existingEventData.TenantId,
            existingEventData.CorrelationId,
            existingEventData.OccurredAtUtc,
            existingEventData.ProposalId,
            existingEventData.EducationalProgramId,
            existingEventData.AcademicPeriodId,
            existingEventData.DivisionHeadId,
            existingEventData.Version,
            existingEventData.Message);

        dbContext.NotificationRecords.Add(existingRecord);
        await dbContext.SaveChangesAsync();

        var newEventData = BuildEventData() with
        {
            EventType = existingEventData.EventType
        };

        var store = new NotificationStore(dbContext);

        // Act & Assert
        await Assert.ThrowsAsync<DbUpdateException>(
            () => store.SaveAsync(newEventData, CancellationToken.None));

        Assert.True(
            await dbContext.NotificationRecords
                .AsNoTracking()
                .AnyAsync(record => record.SourceEventId == existingEventData.EventId));

        Assert.False(
            await dbContext.InboxMessages
                .AsNoTracking()
                .AnyAsync(message => message.Id == newEventData.EventId));

        var trackedEntries = dbContext.ChangeTracker.Entries().ToList();

        var trackedEntry = Assert.Single(trackedEntries);

        Assert.Same(existingRecord, trackedEntry.Entity);
        Assert.Equal(EntityState.Unchanged, trackedEntry.State);
    }


}
