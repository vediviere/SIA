using SIA.AcademicStaffService.Application.Common.Exceptions;
using SIA.AcademicStaffService.Application.UseCases.Persons;
using SIA.AcademicStaffService.Contracts.Requests.Persons;
using SIA.AcademicStaffService.Domain.Entities;
using SIA.AcademicStaffService.Tests.Common.Fakes;

namespace SIA.AcademicStaffService.Tests.Application.UseCases.Persons;

/// <summary>
/// Vincular cuenta y persona (PLAN-11, reglas 6 a 13).
/// </summary>
public sealed class LinkAccountUseCaseTests
{
    private const string PersonEmail = "ana@example.com";

    private static readonly Guid ActorUserId = Guid.NewGuid();
    private static readonly Guid CorrelationId = Guid.NewGuid();

    [Fact]
    public async Task ExecuteAsync_WithValidData_ShouldLinkAndPublishEvent()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var person = CreatePerson(tenantId);
        var dataStore = new FakePersonDataStore { PersonById = person };

        var response = await Execute(dataStore, tenantId, person.Id, userId);

        Assert.True(response.Linked);
        Assert.Equal(person.Id, response.PersonId);
        Assert.Equal(userId, response.UserId);
        Assert.Equal(userId, person.UserId);
        Assert.Same(person, dataStore.LinkedPerson);

        var integrationEvent = Assert.IsType<SIA.AcademicStaffService.Contracts.IntegrationEvents.Persons.PersonAccountLinkedIntegrationEvent>(dataStore.LinkedEvent);
        Assert.Equal(tenantId, integrationEvent.TenantId);
        Assert.Equal(person.Id, integrationEvent.PersonId);
        Assert.Equal(userId, integrationEvent.UserId);
        Assert.Equal(ActorUserId, integrationEvent.LinkedByUserId);
        Assert.Equal(CorrelationId, integrationEvent.CorrelationId);
        Assert.NotEqual(Guid.Empty, integrationEvent.EventId);
    }

    [Theory]
    [InlineData("ANA@EXAMPLE.COM")]
    [InlineData("  ana@example.com  ")]
    public async Task ExecuteAsync_WithEmailInDifferentCaseOrSpaces_ShouldLink(string email)
    {
        var tenantId = Guid.NewGuid();
        var person = CreatePerson(tenantId);
        var dataStore = new FakePersonDataStore { PersonById = person };

        var response = await Execute(dataStore, tenantId, person.Id, Guid.NewGuid(), email);

        Assert.True(response.Linked);
    }

    [Fact]
    public async Task ExecuteAsync_WithDifferentEmail_ShouldThrowConflict()
    {
        var tenantId = Guid.NewGuid();
        var person = CreatePerson(tenantId);
        var dataStore = new FakePersonDataStore { PersonById = person };

        await Assert.ThrowsAsync<AccountEmailMismatchException>(() =>
            Execute(dataStore, tenantId, person.Id, Guid.NewGuid(), "otra@example.com"));

        Assert.Null(person.UserId);
        Assert.Equal(0, dataStore.LinkUserCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenPersonIsInactive_ShouldThrowConflict()
    {
        var tenantId = Guid.NewGuid();
        var person = CreatePerson(tenantId);
        person.Deactivate();
        var dataStore = new FakePersonDataStore { PersonById = person };

        await Assert.ThrowsAsync<PersonInactiveException>(() => Execute(dataStore, tenantId, person.Id, Guid.NewGuid()));

        Assert.Equal(0, dataStore.LinkUserCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenSameLinkButPersonIsInactive_ShouldThrowConflict()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var person = CreatePerson(tenantId);
        person.LinkUser(userId);
        person.Deactivate();
        var dataStore = new FakePersonDataStore { PersonById = person };

        await Assert.ThrowsAsync<PersonInactiveException>(() => Execute(dataStore, tenantId, person.Id, userId));
    }

    [Fact]
    public async Task ExecuteAsync_WhenSameLinkButEmailDiffers_ShouldThrowConflict()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var person = CreatePerson(tenantId);
        person.LinkUser(userId);
        var dataStore = new FakePersonDataStore { PersonById = person };

        await Assert.ThrowsAsync<AccountEmailMismatchException>(() =>
            Execute(dataStore, tenantId, person.Id, userId, "otra@example.com"));
    }

    [Fact]
    public async Task ExecuteAsync_WithSameLink_ShouldReturnNotLinkedWithoutEvent()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var person = CreatePerson(tenantId);
        person.LinkUser(userId);
        var dataStore = new FakePersonDataStore { PersonById = person, ExistingPersons = { person } };

        var response = await Execute(dataStore, tenantId, person.Id, userId);

        Assert.False(response.Linked);
        Assert.Equal(userId, response.UserId);
        Assert.Equal(0, dataStore.LinkUserCallCount);
        Assert.Null(dataStore.LinkedEvent);
    }

    [Fact]
    public async Task ExecuteAsync_WhenPersonHasAnotherAccount_ShouldThrowConflict()
    {
        var tenantId = Guid.NewGuid();
        var person = CreatePerson(tenantId);
        person.LinkUser(Guid.NewGuid());
        var dataStore = new FakePersonDataStore { PersonById = person };

        await Assert.ThrowsAsync<PersonAlreadyLinkedException>(() => Execute(dataStore, tenantId, person.Id, Guid.NewGuid()));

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
        var dataStore = new FakePersonDataStore { PersonById = person, ExistingPersons = { otherPerson } };

        await Assert.ThrowsAsync<UserAlreadyLinkedException>(() => Execute(dataStore, tenantId, person.Id, userId));

        Assert.Null(person.UserId);
        Assert.Equal(0, dataStore.LinkUserCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserIsLinkedInAnotherTenant_ShouldLink()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var person = CreatePerson(tenantId);
        var personInOtherTenant = CreatePerson(Guid.NewGuid());
        personInOtherTenant.LinkUser(userId);
        var dataStore = new FakePersonDataStore { PersonById = person, ExistingPersons = { personInOtherTenant } };

        var response = await Execute(dataStore, tenantId, person.Id, userId);

        Assert.True(response.Linked);
        Assert.Equal(userId, person.UserId);
    }

    [Fact]
    public async Task ExecuteAsync_WhenConcurrentRequestLinkedSameAccount_ShouldReturnNotLinked()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var person = CreatePerson(tenantId);
        var dataStore = new FakePersonDataStore
        {
            PersonById = person,
            SimulateConcurrencyConflict = true,
            UserIdAfterConcurrentChange = userId
        };

        var response = await Execute(dataStore, tenantId, person.Id, userId);

        Assert.False(response.Linked);
        Assert.Equal(userId, response.UserId);
        Assert.Null(dataStore.LinkedEvent);
    }

    [Fact]
    public async Task ExecuteAsync_WhenConcurrentRequestLinkedAnotherAccount_ShouldThrowConflict()
    {
        var tenantId = Guid.NewGuid();
        var person = CreatePerson(tenantId);
        var dataStore = new FakePersonDataStore
        {
            PersonById = person,
            SimulateConcurrencyConflict = true,
            UserIdAfterConcurrentChange = Guid.NewGuid()
        };

        await Assert.ThrowsAsync<PersonConcurrencyConflictException>(() => Execute(dataStore, tenantId, person.Id, Guid.NewGuid()));
    }

    [Fact]
    public async Task ExecuteAsync_WhenAnotherPersonTookAccountConcurrently_ShouldThrowConflict()
    {
        var tenantId = Guid.NewGuid();
        var person = CreatePerson(tenantId);
        var dataStore = new FakePersonDataStore { PersonById = person, SimulateUserTakenByAnotherPerson = true };

        await Assert.ThrowsAsync<UserAlreadyLinkedException>(() => Execute(dataStore, tenantId, person.Id, Guid.NewGuid()));
    }

    [Fact]
    public async Task ExecuteAsync_WhenPersonDoesNotExistInTenant_ShouldThrowNotFound()
    {
        var dataStore = new FakePersonDataStore();

        await Assert.ThrowsAsync<PersonNotFoundException>(() => Execute(dataStore, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()));

        Assert.Equal(0, dataStore.LinkUserCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WithEmptyIds_ShouldThrowArgumentException()
    {
        var useCase = new LinkAccountUseCase(new FakePersonDataStore());
        var request = new LinkAccountRequest { UserId = Guid.NewGuid(), Email = PersonEmail };

        await Assert.ThrowsAsync<ArgumentException>(() => useCase.ExecuteAsync(Guid.Empty, Guid.NewGuid(), request, ActorUserId, CorrelationId, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => useCase.ExecuteAsync(Guid.NewGuid(), Guid.Empty, request, ActorUserId, CorrelationId, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => useCase.ExecuteAsync(Guid.NewGuid(), Guid.NewGuid(), request with { UserId = Guid.Empty }, ActorUserId, CorrelationId, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => useCase.ExecuteAsync(Guid.NewGuid(), Guid.NewGuid(), request, Guid.Empty, CorrelationId, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => useCase.ExecuteAsync(Guid.NewGuid(), Guid.NewGuid(), request, ActorUserId, Guid.Empty, CancellationToken.None));
    }

    private static Task<SIA.AcademicStaffService.Contracts.Responses.Persons.LinkAccountResponse> Execute(
        FakePersonDataStore dataStore,
        Guid tenantId,
        Guid personId,
        Guid userId,
        string email = PersonEmail)
    {
        return new LinkAccountUseCase(dataStore).ExecuteAsync(
            tenantId,
            personId,
            new LinkAccountRequest { UserId = userId, Email = email },
            ActorUserId,
            CorrelationId,
            CancellationToken.None);
    }

    private static Person CreatePerson(Guid tenantId)
    {
        return new Person(tenantId, "EMP-0001", "Ana", "García", "López", "Maestría", PersonEmail, "7821234567");
    }
}
