using SIA.AcademicStaffService.Application.Common.Exceptions;
using SIA.AcademicStaffService.Application.UseCases.Persons;
using SIA.AcademicStaffService.Contracts.Requests.Persons;
using SIA.AcademicStaffService.Domain.Entities;
using SIA.AcademicStaffService.Tests.Common.Fakes;

namespace SIA.AcademicStaffService.Tests.Application.UseCases.Persons;

public sealed class LinkAccountUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_WithValidData_ShouldLinkAccount()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var person = CreatePerson(tenantId);
        var dataStore = new FakePersonDataStore { PersonById = person };
        var useCase = new LinkAccountUseCase(dataStore);

        var response = await useCase.ExecuteAsync(tenantId, person.Id, new LinkAccountRequest
        {
            UserId = userId
        }, CancellationToken.None);

        Assert.True(response.Linked);
        Assert.Equal(person.Id, response.PersonId);
        Assert.Equal(userId, response.UserId);
        Assert.Equal(userId, person.UserId);
        Assert.Same(person, dataStore.LinkedPerson);
        Assert.Equal(1, dataStore.LinkUserCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WithSameLink_ShouldBeIdempotent()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var person = CreatePerson(tenantId);
        person.LinkUser(userId);

        var dataStore = new FakePersonDataStore
        {
            PersonById = person,
            ExistingPersons = { person }
        };

        var useCase = new LinkAccountUseCase(dataStore);

        var response = await useCase.ExecuteAsync(tenantId, person.Id, new LinkAccountRequest
        {
            UserId = userId
        }, CancellationToken.None);

        Assert.False(response.Linked);
        Assert.Equal(person.Id, response.PersonId);
        Assert.Equal(userId, response.UserId);
        Assert.Null(dataStore.LinkedPerson);
        Assert.Equal(0, dataStore.LinkUserCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenPersonHasAnotherAccount_ShouldThrowConflict()
    {
        var tenantId = Guid.NewGuid();
        var person = CreatePerson(tenantId);
        person.LinkUser(Guid.NewGuid());

        var dataStore = new FakePersonDataStore { PersonById = person };
        var useCase = new LinkAccountUseCase(dataStore);

        await Assert.ThrowsAsync<PersonAlreadyLinkedException>(() => useCase.ExecuteAsync(
            tenantId,
            person.Id,
            new LinkAccountRequest { UserId = Guid.NewGuid() },
            CancellationToken.None));

        Assert.Equal(0, dataStore.LinkUserCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserHasAnotherPerson_ShouldThrowConflict()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var person = CreatePerson(tenantId);
        var otherPerson = CreatePerson(tenantId);
        otherPerson.LinkUser(userId);

        var dataStore = new FakePersonDataStore
        {
            PersonById = person,
            ExistingPersons = { otherPerson }
        };

        var useCase = new LinkAccountUseCase(dataStore);

        await Assert.ThrowsAsync<UserAlreadyLinkedException>(() => useCase.ExecuteAsync(
            tenantId,
            person.Id,
            new LinkAccountRequest { UserId = userId },
            CancellationToken.None));

        Assert.Null(person.UserId);
        Assert.Equal(0, dataStore.LinkUserCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserIsLinkedInAnotherTenant_ShouldLinkAccount()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var person = CreatePerson(tenantId);
        var personInOtherTenant = CreatePerson(Guid.NewGuid());
        personInOtherTenant.LinkUser(userId);

        var dataStore = new FakePersonDataStore
        {
            PersonById = person,
            ExistingPersons = { personInOtherTenant }
        };

        var useCase = new LinkAccountUseCase(dataStore);

        var response = await useCase.ExecuteAsync(
            tenantId,
            person.Id,
            new LinkAccountRequest { UserId = userId },
            CancellationToken.None);

        Assert.True(response.Linked);
        Assert.Equal(userId, person.UserId);
        Assert.Equal(1, dataStore.LinkUserCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenPersonDoesNotExistInTenant_ShouldThrowNotFound()
    {
        var dataStore = new FakePersonDataStore();
        var useCase = new LinkAccountUseCase(dataStore);

        await Assert.ThrowsAsync<PersonNotFoundException>(() => useCase.ExecuteAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new LinkAccountRequest { UserId = Guid.NewGuid() },
            CancellationToken.None));

        Assert.Equal(0, dataStore.LinkUserCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WithEmptyTenantId_ShouldThrowArgumentException()
    {
        var dataStore = new FakePersonDataStore();
        var useCase = new LinkAccountUseCase(dataStore);

        await Assert.ThrowsAsync<ArgumentException>(() => useCase.ExecuteAsync(
            Guid.Empty,
            Guid.NewGuid(),
            new LinkAccountRequest { UserId = Guid.NewGuid() },
            CancellationToken.None));
    }

    [Fact]
    public async Task ExecuteAsync_WithEmptyPersonId_ShouldThrowArgumentException()
    {
        var dataStore = new FakePersonDataStore();
        var useCase = new LinkAccountUseCase(dataStore);

        await Assert.ThrowsAsync<ArgumentException>(() => useCase.ExecuteAsync(
            Guid.NewGuid(),
            Guid.Empty,
            new LinkAccountRequest { UserId = Guid.NewGuid() },
            CancellationToken.None));
    }

    [Fact]
    public async Task ExecuteAsync_WithEmptyUserId_ShouldThrowArgumentException()
    {
        var dataStore = new FakePersonDataStore();
        var useCase = new LinkAccountUseCase(dataStore);

        await Assert.ThrowsAsync<ArgumentException>(() => useCase.ExecuteAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new LinkAccountRequest { UserId = Guid.Empty },
            CancellationToken.None));
    }

    private static Person CreatePerson(Guid tenantId)
    {
        return new Person(
            tenantId,
            "EMP-0001",
            "Ana",
            "García",
            "López",
            "Maestría",
            "ana@example.com",
            "7821234567");
    }
}
