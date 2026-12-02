using SIA.AcademicStaffService.Application.Common.Exceptions;
using SIA.AcademicStaffService.Application.Interfaces.DataStores;
using SIA.AcademicStaffService.Contracts.Requests.Persons;
using SIA.AcademicStaffService.Contracts.Responses.Persons;

namespace SIA.AcademicStaffService.Application.UseCases.Persons;

public sealed class LinkAccountUseCase
{
    private readonly IPersonDataStore _dataStore;

    public LinkAccountUseCase(IPersonDataStore dataStore)
    {
        _dataStore = dataStore;
    }

    public async Task<LinkAccountResponse> ExecuteAsync(Guid tenantId, Guid personId, LinkAccountRequest request, CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("El tenant es obligatorio.", nameof(tenantId));
        }

        if (personId == Guid.Empty)
        {
            throw new ArgumentException("La persona es obligatoria.", nameof(personId));
        }

        if (request.UserId == Guid.Empty)
        {
            throw new ArgumentException("El usuario es obligatorio.", nameof(request.UserId));
        }

        var person = await _dataStore.GetPersonByIdAsync(tenantId, personId, cancellationToken);

        if (person is null)
        {
            throw new PersonNotFoundException(personId);
        }

        if (person.UserId == request.UserId)
        {
            return CreateResponse(person, linked: false);
        }

        if (person.UserId.HasValue)
        {
            throw new PersonAlreadyLinkedException(person.Id);
        }

        var userAlreadyLinked = await _dataStore.UserIdExistsAsync(tenantId, request.UserId, cancellationToken);

        if (userAlreadyLinked)
        {
            throw new UserAlreadyLinkedException(request.UserId);
        }

        var linked = person.LinkUser(request.UserId);

        await _dataStore.LinkUserAsync(person, cancellationToken);

        return CreateResponse(person, linked);
    }

    private static LinkAccountResponse CreateResponse(Domain.Entities.Person person, bool linked)
    {
        return new LinkAccountResponse
        {
            PersonId = person.Id,
            UserId = person.UserId!.Value,
            Linked = linked
        };
    }
}
