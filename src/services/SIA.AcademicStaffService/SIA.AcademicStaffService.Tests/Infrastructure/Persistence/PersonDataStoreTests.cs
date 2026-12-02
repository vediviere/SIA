using Microsoft.EntityFrameworkCore;
using SIA.AcademicStaffService.Application.Common.Exceptions;
using SIA.AcademicStaffService.Contracts.IntegrationEvents.Persons;
using SIA.AcademicStaffService.Domain.Entities;
using SIA.AcademicStaffService.Infrastructure.Persistence.Contexts;
using SIA.AcademicStaffService.Infrastructure.Persistence.DataStores;
using SIA.AcademicStaffService.Tests.Common.Fakes;
using SIA.BuildingBlocks.Infrastructure.Tenancy;

namespace SIA.AcademicStaffService.Tests.Infrastructure.Persistence;

public sealed class PersonDataStoreTests
{
    [Fact]
    public void Model_PersonUserIdIndex_ShouldBeUniquePerTenantAndFiltered()
    {
        var options = new DbContextOptionsBuilder<AcademicStaffDbContext>()
            .UseSqlServer("Server=localhost;Database=ModelOnly;Trusted_Connection=True;")
            .Options;

        // Solo se inspecciona el modelo; el tenant no interviene.
        using var dbContext = new AcademicStaffDbContext(options, new FakeCurrentTenant(Guid.NewGuid()));

        var personType = dbContext.Model.FindEntityType(typeof(Person))!;
        var userIdIndex = Assert.Single(
            personType.GetIndexes(),
            index => index.Properties.Any(property => property.Name == nameof(Person.UserId)));

        Assert.Equal(
            [nameof(Person.TenantId), nameof(Person.UserId)],
            userIdIndex.Properties.Select(property => property.Name));
        Assert.True(userIdIndex.IsUnique);
        Assert.Equal("[UserId] IS NOT NULL", userIdIndex.GetFilter());

        var userIdProperty = personType.FindProperty(nameof(Person.UserId))!;
        Assert.True(userIdProperty.IsNullable);
        Assert.True(userIdProperty.IsConcurrencyToken);
    }

    [Fact]
    public async Task UserIdExistsAsync_WhenUserIsLinkedInSameTenant_ShouldReturnTrue()
    {
        var databaseName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        await SeedLinkedPersonAsync(databaseName, tenantId, userId);

        await using var dbContext = CreateInMemoryContext(databaseName, tenantId);
        var dataStore = new PersonDataStore(dbContext);

        var exists = await dataStore.UserIdExistsAsync(tenantId, userId, CancellationToken.None);

        Assert.True(exists);
    }

    [Fact]
    public async Task UserIdExistsAsync_WhenUserIsLinkedInAnotherTenant_ShouldReturnFalse()
    {
        var databaseName = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid();
        await SeedLinkedPersonAsync(databaseName, Guid.NewGuid(), userId);
        var otherTenantId = Guid.NewGuid();

        await using var dbContext = CreateInMemoryContext(databaseName, otherTenantId);
        var dataStore = new PersonDataStore(dbContext);

        var exists = await dataStore.UserIdExistsAsync(otherTenantId, userId, CancellationToken.None);

        Assert.False(exists);
    }

    [Fact]
    public async Task DeactivatePersonWithOutboxAsync_WhenAccountWasLinkedConcurrently_ShouldThrowConflict()
    {
        var databaseName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var personId = await SeedPersonAsync(databaseName, tenantId);

        await using var staleContext = CreateInMemoryContext(databaseName, tenantId);
        var staleDataStore = new PersonDataStore(staleContext);
        var stalePerson = (await staleDataStore.GetPersonByIdAsync(tenantId, personId, CancellationToken.None))!;

        await using (var concurrentContext = CreateInMemoryContext(databaseName, tenantId))
        {
            var concurrentDataStore = new PersonDataStore(concurrentContext);
            var concurrentPerson = (await concurrentDataStore.GetPersonByIdAsync(tenantId, personId, CancellationToken.None))!;
            concurrentPerson.LinkUser(Guid.NewGuid());
            await concurrentDataStore.LinkUserAsync(concurrentPerson, CancellationToken.None);
        }

        stalePerson.Deactivate();
        var integrationEvent = new PersonDeactivatedIntegrationEvent
        {
            EventId = Guid.NewGuid(),
            CorrelationId = Guid.NewGuid(),
            OccurredAtUtc = DateTime.UtcNow,
            TenantId = tenantId,
            PersonId = personId
        };

        var exception = await Assert.ThrowsAsync<PersonConcurrencyConflictException>(
            () => staleDataStore.DeactivatePersonWithOutboxAsync(stalePerson, integrationEvent, CancellationToken.None));

        Assert.Contains(personId.ToString(), exception.Message);

        await using var verificationContext = CreateInMemoryContext(databaseName, tenantId);
        var storedPerson = await verificationContext.Persons.AsNoTracking().SingleAsync(person => person.Id == personId);
        Assert.True(storedPerson.Status);
        Assert.NotNull(storedPerson.UserId);

        // InMemory no es transaccional: no puede demostrar que el OutboxMessage se revierte.
        // En SQL Server, SaveChangesAsync envuelve persona y Outbox en una sola transacción.
    }

    // Con el filtro global de tenant (ADR-03), cada contexto opera sobre el tenant indicado, como en producción.
    private static AcademicStaffDbContext CreateInMemoryContext(string databaseName, Guid tenantId)
    {
        var options = new DbContextOptionsBuilder<AcademicStaffDbContext>()
            .UseInMemoryDatabase(databaseName)
            .AddInterceptors(new TenantWriteGuardInterceptor())
            .Options;

        return new AcademicStaffDbContext(options, new FakeCurrentTenant(tenantId));
    }

    private static async Task<Guid> SeedPersonAsync(string databaseName, Guid tenantId)
    {
        await using var dbContext = CreateInMemoryContext(databaseName, tenantId);
        var person = CreatePerson(tenantId);

        dbContext.Persons.Add(person);
        await dbContext.SaveChangesAsync();

        return person.Id;
    }

    private static async Task SeedLinkedPersonAsync(string databaseName, Guid tenantId, Guid userId)
    {
        await using var dbContext = CreateInMemoryContext(databaseName, tenantId);
        var person = CreatePerson(tenantId);
        person.LinkUser(userId);

        dbContext.Persons.Add(person);
        await dbContext.SaveChangesAsync();
    }

    private static Person CreatePerson(Guid tenantId)
    {
        return new Person(
            tenantId,
            $"EMP-{Guid.NewGuid():N}"[..20],
            "Ana",
            "García",
            "López",
            "Maestría",
            "ana@example.com",
            "7821234567");
    }
}
