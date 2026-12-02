using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SIA.AcademicStaffService.Application.Common.Exceptions;
using SIA.AcademicStaffService.Application.Interfaces.DataStores;
using SIA.AcademicStaffService.Contracts.IntegrationEvents;
using SIA.AcademicStaffService.Contracts.IntegrationEvents.Persons;
using SIA.AcademicStaffService.Domain.Entities;
using SIA.AcademicStaffService.Infrastructure.Persistence.Contexts;
using SIA.BuildingBlocks.Infrastructure.Tenancy;
using SIA.BuildingBlocks.Messaging.Outbox;

namespace SIA.AcademicStaffService.Infrastructure.Persistence.DataStores;

public sealed class PersonDataStore : IPersonDataStore
{
    private readonly AcademicStaffDbContext _dbContext;

    public PersonDataStore(AcademicStaffDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> EmployeeNumberExistsAsync(string employeeNumber, CancellationToken cancellationToken)
    {
        // Excepción documentada del filtro de tenant (ADR-03): el índice único de EmployeeNumber es global,
        // así que la validación también debe serlo para responder 409 y no chocar con el índice.
        return _dbContext.Persons
            .IgnoreQueryFilters([TenantQueryFilterExtensions.FilterName])
            .AnyAsync(person => person.EmployeeNumber == employeeNumber, cancellationToken);
    }

    public Task<Person?> GetPersonByIdAsync(Guid tenantId, Guid personId, CancellationToken cancellationToken)
    {
        return _dbContext.Persons.FirstOrDefaultAsync(
            person => person.TenantId == tenantId && person.Id == personId,
            cancellationToken);
    }

    public Task<bool> UserIdExistsAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken)
    {
        return _dbContext.Persons
            .AsNoTracking()
            .AnyAsync(person => person.TenantId == tenantId && person.UserId == userId, cancellationToken);
    }

    public async Task LinkUserAsync(Person person, CancellationToken cancellationToken)
    {
        _dbContext.Persons.Update(person);
        await SavePersonChangesAsync(person, cancellationToken);
    }

    public async Task AddPersonWithOutboxAsync(Person person, PersonCreatedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(integrationEvent);
        var outboxMessage = new OutboxMessage(AcademicStaffIntegrationEventTypes.PersonCreatedV1, payload, integrationEvent.CorrelationId);

        await _dbContext.Persons.AddAsync(person, cancellationToken);
        await _dbContext.OutboxMessages.AddAsync(outboxMessage, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdatePersonWithOutboxAsync(Person person, PersonUpdatedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(integrationEvent);
        var outboxMessage = new OutboxMessage(AcademicStaffIntegrationEventTypes.PersonUpdatedV1, payload, integrationEvent.CorrelationId);

        _dbContext.Persons.Update(person);
        await _dbContext.OutboxMessages.AddAsync(outboxMessage, cancellationToken);
        await SavePersonChangesAsync(person, cancellationToken);
    }

    public async Task ActivatePersonWithOutboxAsync(Person person, PersonActivatedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(integrationEvent);
        var outboxMessage = new OutboxMessage(AcademicStaffIntegrationEventTypes.PersonActivatedV1, payload, integrationEvent.CorrelationId);

        _dbContext.Persons.Update(person);
        await _dbContext.OutboxMessages.AddAsync(outboxMessage, cancellationToken);
        await SavePersonChangesAsync(person, cancellationToken);
    }

    public async Task DeactivatePersonWithOutboxAsync(Person person, PersonDeactivatedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(integrationEvent);
        var outboxMessage = new OutboxMessage(AcademicStaffIntegrationEventTypes.PersonDeactivatedV1, payload, integrationEvent.CorrelationId);

        _dbContext.Persons.Update(person);
        await _dbContext.OutboxMessages.AddAsync(outboxMessage, cancellationToken);
        await SavePersonChangesAsync(person, cancellationToken);
    }

    private async Task SavePersonChangesAsync(Person person, CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new PersonConcurrencyConflictException(person.Id);
        }
    }
}
