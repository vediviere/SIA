using SIA.AcademicStaffService.Application.Common.Exceptions;
using SIA.AcademicStaffService.Application.UseCases.Persons;
using SIA.AcademicStaffService.Domain.Entities;
using SIA.AcademicStaffService.Tests.Common.Fakes;

namespace SIA.AcademicStaffService.Tests.Application.UseCases.Persons;

/// <summary>
/// Desvincular cuenta y persona (PLAN-11, reglas 15 a 19).
/// </summary>
public sealed class UnlinkAccountUseCaseTests
{
    private static readonly Guid ActorUserId = Guid.NewGuid();
    private static readonly Guid CorrelationId = Guid.NewGuid();

    [Fact]
    public async Task ExecuteAsync_WhenLinkedToSameAccount_ShouldUnlinkAndPublishEvent()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var person = CreateLinkedPerson(tenantId, userId);
        var dataStore = new FakePersonDataStore { PersonById = person };

        var unlinked = await Execute(dataStore, tenantId, person.Id, userId);

        Assert.True(unlinked);
        Assert.Null(person.UserId);
        Assert.Same(person, dataStore.UnlinkedPerson);
        var integrationEvent = dataStore.UnlinkedEvent!;
        Assert.Equal(tenantId, integrationEvent.TenantId);
        Assert.Equal(person.Id, integrationEvent.PersonId);
        Assert.Equal(userId, integrationEvent.UserId);
        Assert.Equal(ActorUserId, integrationEvent.UnlinkedByUserId);
        Assert.Equal(CorrelationId, integrationEvent.CorrelationId);
    }

    [Fact]
    public async Task ExecuteAsync_WhenPersonIsInactive_ShouldStillUnlink()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var person = CreateLinkedPerson(tenantId, userId);
        person.Deactivate();
        var dataStore = new FakePersonDataStore { PersonById = person };

        Assert.True(await Execute(dataStore, tenantId, person.Id, userId));
        Assert.Null(person.UserId);
    }

    [Fact]
    public async Task ExecuteAsync_WhenPersonHasNoLink_ShouldReturnFalseWithoutEvent()
    {
        var tenantId = Guid.NewGuid();
        var person = new Person(tenantId, "EMP-0001", "Ana", "García", "López", "Maestría", "ana@example.com", "7821234567");
        var dataStore = new FakePersonDataStore { PersonById = person };

        var unlinked = await Execute(dataStore, tenantId, person.Id, Guid.NewGuid());

        Assert.False(unlinked);
        Assert.Equal(0, dataStore.UnlinkUserCallCount);
        Assert.Null(dataStore.UnlinkedEvent);
    }

    [Fact]
    public async Task ExecuteAsync_WhenLinkedToAnotherAccount_ShouldThrowConflictWithoutChanges()
    {
        var tenantId = Guid.NewGuid();
        var linkedUserId = Guid.NewGuid();
        var person = CreateLinkedPerson(tenantId, linkedUserId);
        var dataStore = new FakePersonDataStore { PersonById = person };

        await Assert.ThrowsAsync<PersonLinkedToAnotherAccountException>(() => Execute(dataStore, tenantId, person.Id, Guid.NewGuid()));

        Assert.Equal(linkedUserId, person.UserId);
        Assert.Equal(0, dataStore.UnlinkUserCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenPersonDoesNotExist_ShouldThrowNotFound()
    {
        await Assert.ThrowsAsync<PersonNotFoundException>(() =>
            Execute(new FakePersonDataStore(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()));
    }

    [Fact]
    public async Task ExecuteAsync_WhenConcurrentRequestAlreadyUnlinked_ShouldReturnFalse()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var person = CreateLinkedPerson(tenantId, userId);
        var dataStore = new FakePersonDataStore
        {
            PersonById = person,
            SimulateConcurrencyConflict = true,
            UserIdAfterConcurrentChange = null
        };

        Assert.False(await Execute(dataStore, tenantId, person.Id, userId));
        Assert.Null(dataStore.UnlinkedEvent);
    }

    [Fact]
    public async Task ExecuteAsync_WithEmptyIds_ShouldThrowArgumentException()
    {
        var useCase = new UnlinkAccountUseCase(new FakePersonDataStore());

        await Assert.ThrowsAsync<ArgumentException>(() => useCase.ExecuteAsync(Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), ActorUserId, CorrelationId, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => useCase.ExecuteAsync(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), ActorUserId, CorrelationId, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => useCase.ExecuteAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, ActorUserId, CorrelationId, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => useCase.ExecuteAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, CorrelationId, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => useCase.ExecuteAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ActorUserId, Guid.Empty, CancellationToken.None));
    }

    private static Task<bool> Execute(FakePersonDataStore dataStore, Guid tenantId, Guid personId, Guid userId)
    {
        return new UnlinkAccountUseCase(dataStore).ExecuteAsync(tenantId, personId, userId, ActorUserId, CorrelationId, CancellationToken.None);
    }

    private static Person CreateLinkedPerson(Guid tenantId, Guid userId)
    {
        var person = new Person(tenantId, "EMP-0001", "Ana", "García", "López", "Maestría", "ana@example.com", "7821234567");
        person.LinkUser(userId);
        return person;
    }
}
