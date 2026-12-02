using SIA.AcademicStaffService.Application.Common.Exceptions;
using SIA.AcademicStaffService.Application.Interfaces.DataStores;
using SIA.AcademicStaffService.Contracts.IntegrationEvents.Persons;
using SIA.AcademicStaffService.Domain.Entities;

namespace SIA.AcademicStaffService.Tests.Common.Fakes;

public sealed class FakePersonDataStore : IPersonDataStore
{
    public Person? PersonById { get; set; }
    public bool EmployeeNumberExistsResult { get; set; }

    public List<Person> ExistingPersons { get; } = [];

    public Person? AddedPerson { get; private set; }
    public PersonCreatedIntegrationEvent? AddedEvent { get; private set; }

    public Person? UpdatedPerson { get; private set; }
    public PersonUpdatedIntegrationEvent? UpdatedEvent { get; private set; }

    public Person? LinkedPerson { get; private set; }
    public PersonAccountLinkedIntegrationEvent? LinkedEvent { get; private set; }
    public int LinkUserCallCount { get; private set; }

    public Person? UnlinkedPerson { get; private set; }
    public PersonAccountUnlinkedIntegrationEvent? UnlinkedEvent { get; private set; }
    public int UnlinkUserCallCount { get; private set; }

    /// <summary>
    /// Simula que otra solicitud cambió el vínculo primero: guardar lanza
    /// <see cref="PersonConcurrencyConflictException"/> y <see cref="ReloadAsync"/> deja este valor en la persona.
    /// </summary>
    public bool SimulateConcurrencyConflict { get; set; }

    public Guid? UserIdAfterConcurrentChange { get; set; }

    public bool SimulateUserTakenByAnotherPerson { get; set; }

    public Person? ActivatedPerson { get; private set; }
    public PersonActivatedIntegrationEvent? ActivatedEvent { get; private set; }

    public Person? DeactivatedPerson { get; private set; }
    public PersonDeactivatedIntegrationEvent? DeactivatedEvent { get; private set; }

    public Task<bool> EmployeeNumberExistsAsync(string employeeNumber, CancellationToken cancellationToken)
        => Task.FromResult(EmployeeNumberExistsResult);

    public Task<Person?> GetPersonByIdAsync(Guid tenantId, Guid personId, CancellationToken cancellationToken)
        => Task.FromResult(PersonById);

    public Task<bool> UserIdExistsAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken)
        => Task.FromResult(ExistingPersons.Exists(person => person.TenantId == tenantId && person.UserId == userId));

    public Task LinkUserWithOutboxAsync(Person person, PersonAccountLinkedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        LinkUserCallCount++;

        if (SimulateConcurrencyConflict)
        {
            throw new PersonConcurrencyConflictException(person.Id);
        }

        if (SimulateUserTakenByAnotherPerson)
        {
            throw new UserAlreadyLinkedException(integrationEvent.UserId);
        }

        LinkedPerson = person;
        LinkedEvent = integrationEvent;
        return Task.CompletedTask;
    }

    public Task UnlinkUserWithOutboxAsync(Person person, PersonAccountUnlinkedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        UnlinkUserCallCount++;

        if (SimulateConcurrencyConflict)
        {
            throw new PersonConcurrencyConflictException(person.Id);
        }

        UnlinkedPerson = person;
        UnlinkedEvent = integrationEvent;
        return Task.CompletedTask;
    }

    public Task ReloadAsync(Person person, CancellationToken cancellationToken)
    {
        // Deja la persona como la guardó la otra solicitud, usando solo los métodos de dominio.
        if (person.UserId.HasValue)
        {
            person.UnlinkUser(person.UserId.Value);
        }

        if (UserIdAfterConcurrentChange.HasValue)
        {
            person.LinkUser(UserIdAfterConcurrentChange.Value);
        }

        return Task.CompletedTask;
    }

    public Task AddPersonWithOutboxAsync(Person person, PersonCreatedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        AddedPerson = person;
        AddedEvent = integrationEvent;
        return Task.CompletedTask;
    }

    public Task UpdatePersonWithOutboxAsync(Person person, PersonUpdatedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        UpdatedPerson = person;
        UpdatedEvent = integrationEvent;
        return Task.CompletedTask;
    }

    public Task ActivatePersonWithOutboxAsync(Person person, PersonActivatedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        ActivatedPerson = person;
        ActivatedEvent = integrationEvent;
        return Task.CompletedTask;
    }

    public Task DeactivatePersonWithOutboxAsync(Person person, PersonDeactivatedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        DeactivatedPerson = person;
        DeactivatedEvent = integrationEvent;
        return Task.CompletedTask;
    }
}