using System.Text.Json;
using Microsoft.Data.SqlClient;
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
    // Violación de índice único en SQL Server.
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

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

    public Task LinkUserWithOutboxAsync(Person person, PersonAccountLinkedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        var outboxMessage = new OutboxMessage(
            AcademicStaffIntegrationEventTypes.PersonAccountLinkedV1,
            JsonSerializer.Serialize(integrationEvent),
            integrationEvent.CorrelationId);

        return SaveLinkChangeAsync(person, outboxMessage, cancellationToken);
    }

    public Task UnlinkUserWithOutboxAsync(Person person, PersonAccountUnlinkedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        var outboxMessage = new OutboxMessage(
            AcademicStaffIntegrationEventTypes.PersonAccountUnlinkedV1,
            JsonSerializer.Serialize(integrationEvent),
            integrationEvent.CorrelationId);

        return SaveLinkChangeAsync(person, outboxMessage, cancellationToken);
    }

    public Task ReloadAsync(Person person, CancellationToken cancellationToken)
    {
        return _dbContext.Entry(person).ReloadAsync(cancellationToken);
    }

    // Vincular y desvincular solo escriben UserId y UpdatedAtUtc (PLAN-11, regla 13): la persona viene rastreada
    // desde GetPersonByIdAsync, así que no se llama a Update() (que marcaría todas las columnas y podría revertir
    // cambios concurrentes de otros datos). UserId es token de concurrencia.
    private async Task SaveLinkChangeAsync(Person person, OutboxMessage outboxMessage, CancellationToken cancellationToken)
    {
        if (_dbContext.Entry(person).State == EntityState.Detached)
        {
            throw new InvalidOperationException("La persona debe obtenerse de este contexto antes de cambiar su vínculo.");
        }

        await _dbContext.OutboxMessages.AddAsync(outboxMessage, cancellationToken);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            _dbContext.Entry(outboxMessage).State = EntityState.Detached;
            throw new PersonConcurrencyConflictException(person.Id);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation })
        {
            // Otra persona del tenant tomó la misma cuenta en paralelo: índice único (TenantId, UserId).
            _dbContext.Entry(outboxMessage).State = EntityState.Detached;
            var userId = person.UserId ?? Guid.Empty;
            await ReloadAsync(person, cancellationToken);
            throw new UserAlreadyLinkedException(userId);
        }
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
