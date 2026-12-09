using SIA.AcademicStaffService.Application.Common.Exceptions;
using SIA.AcademicStaffService.Application.Interfaces.DataStores;
using SIA.AcademicStaffService.Contracts.IntegrationEvents.Persons;
using SIA.AcademicStaffService.Contracts.Requests.Persons;
using SIA.AcademicStaffService.Contracts.Responses.Persons;
using SIA.AcademicStaffService.Domain.Entities;

namespace SIA.AcademicStaffService.Application.UseCases.Persons;

/// <summary>
/// Vincula una cuenta institucional con una persona del tenant (PLAN-11, reglas 6 a 13). La cuenta, su estado y
/// sus roles ya los validó IdentityService.
/// </summary>
public sealed class LinkAccountUseCase
{
    private readonly IPersonDataStore _dataStore;

    public LinkAccountUseCase(IPersonDataStore dataStore)
    {
        _dataStore = dataStore;
    }

    public async Task<LinkAccountResponse> ExecuteAsync(
        Guid tenantId,
        Guid personId,
        LinkAccountRequest request,
        Guid actorUserId,
        Guid correlationId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateIds(tenantId, personId, request.UserId, actorUserId, correlationId);

        var person = await _dataStore.GetPersonByIdAsync(tenantId, personId, cancellationToken)
            ?? throw new PersonNotFoundException(personId);

        // Reglas 7 y 8: se validan aunque el vínculo ya exista.
        if (!person.Status)
        {
            throw new PersonInactiveException(person.Id);
        }

        if (!person.EmailMatches(request.Email))
        {
            throw new AccountEmailMismatchException(person.Id);
        }

        // Regla 11: repetir un vínculo válido no modifica datos ni publica eventos.
        if (person.UserId == request.UserId)
        {
            return CreateResponse(person, linked: false);
        }

        if (person.UserId.HasValue)
        {
            throw new PersonAlreadyLinkedException(person.Id);
        }

        if (await _dataStore.UserIdExistsAsync(tenantId, request.UserId, cancellationToken))
        {
            throw new UserAlreadyLinkedException(request.UserId);
        }

        person.LinkUser(request.UserId);

        var integrationEvent = new PersonAccountLinkedIntegrationEvent
        {
            EventId = Guid.NewGuid(),
            CorrelationId = correlationId,
            OccurredAtUtc = DateTime.UtcNow,
            TenantId = person.TenantId,
            PersonId = person.Id,
            UserId = request.UserId,
            LinkedByUserId = actorUserId
        };

        try
        {
            await _dataStore.LinkUserWithOutboxAsync(person, integrationEvent, cancellationToken);
        }
        catch (PersonConcurrencyConflictException)
        {
            // Regla 12: otra solicitud cambió la persona primero. Si dejó el mismo vínculo, el resultado es el
            // pedido y se responde 200 sin evento; si dejó otro, es un conflicto.
            await _dataStore.ReloadAsync(person, cancellationToken);

            if (person.UserId == request.UserId)
            {
                return CreateResponse(person, linked: false);
            }

            throw;
        }

        return CreateResponse(person, linked: true);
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
            throw new ArgumentException("El usuario que realiza el vínculo es obligatorio.", nameof(actorUserId));
        }

        if (correlationId == Guid.Empty)
        {
            throw new ArgumentException("El identificador de correlación es obligatorio.", nameof(correlationId));
        }
    }

    private static LinkAccountResponse CreateResponse(Person person, bool linked)
    {
        return new LinkAccountResponse
        {
            PersonId = person.Id,
            UserId = person.UserId!.Value,
            Linked = linked
        };
    }
}
