using SIA.AcademicStaffService.Application.Common.Exceptions;
using SIA.AcademicStaffService.Application.Interfaces.DataStores;
using SIA.AcademicStaffService.Contracts.IntegrationEvents.Persons;

namespace SIA.AcademicStaffService.Application.UseCases.Persons;

/// <summary>
/// Quita el vínculo entre una cuenta y una persona del tenant (PLAN-11, reglas 15 a 19). No exige persona activa ni
/// coincidencia de correo.
/// </summary>
public sealed class UnlinkAccountUseCase
{
    private readonly IPersonDataStore _dataStore;

    public UnlinkAccountUseCase(IPersonDataStore dataStore)
    {
        _dataStore = dataStore;
    }

    /// <returns><c>true</c> si se eliminó el vínculo; <c>false</c> si la persona no tenía vínculo.</returns>
    public async Task<bool> ExecuteAsync(
        Guid tenantId,
        Guid personId,
        Guid userId,
        Guid actorUserId,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        ValidateIds(tenantId, personId, userId, actorUserId, correlationId);

        var person = await _dataStore.GetPersonByIdAsync(tenantId, personId, cancellationToken)
            ?? throw new PersonNotFoundException(personId);

        // Regla 18: sin vínculo no hay cambio ni evento.
        if (!person.UserId.HasValue)
        {
            return false;
        }

        // Regla 19: vinculada con otra cuenta, no se modifica nada.
        if (person.UserId != userId)
        {
            throw new PersonLinkedToAnotherAccountException(person.Id, userId);
        }

        person.UnlinkUser(userId);

        var integrationEvent = new PersonAccountUnlinkedIntegrationEvent
        {
            EventId = Guid.NewGuid(),
            CorrelationId = correlationId,
            OccurredAtUtc = DateTime.UtcNow,
            TenantId = person.TenantId,
            PersonId = person.Id,
            UserId = userId,
            UnlinkedByUserId = actorUserId
        };

        try
        {
            await _dataStore.UnlinkUserWithOutboxAsync(person, integrationEvent, cancellationToken);
        }
        catch (PersonConcurrencyConflictException)
        {
            // Otra solicitud cambió la persona primero. Si ya quedó sin vínculo, el resultado es el pedido.
            await _dataStore.ReloadAsync(person, cancellationToken);

            if (!person.UserId.HasValue)
            {
                return false;
            }

            throw;
        }

        return true;
    }

    private static void ValidateIds(Guid tenantId, Guid personId, Guid userId, Guid actorUserId, Guid correlationId)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("El tenant es obligatorio.", nameof(tenantId));
        }

        if (personId == Guid.Empty)
        {
            throw new ArgumentException("La persona es obligatoria.", nameof(personId));
        }

        if (userId == Guid.Empty)
        {
            throw new ArgumentException("El usuario es obligatorio.", nameof(userId));
        }

        if (actorUserId == Guid.Empty)
        {
            throw new ArgumentException("El usuario que quita el vínculo es obligatorio.", nameof(actorUserId));
        }

        if (correlationId == Guid.Empty)
        {
            throw new ArgumentException("El identificador de correlación es obligatorio.", nameof(correlationId));
        }
    }
}
