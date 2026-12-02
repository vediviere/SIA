using SIA.AcademicStaffService.Contracts.IntegrationEvents.Persons;
using SIA.AcademicStaffService.Domain.Entities;

namespace SIA.AcademicStaffService.Application.Interfaces.DataStores;

public interface IPersonDataStore
{
    Task<bool> EmployeeNumberExistsAsync(string employeeNumber, CancellationToken cancellationToken);

    Task AddPersonWithOutboxAsync(Person person, PersonCreatedIntegrationEvent integrationEvent, CancellationToken cancellationToken);

    Task<Person?> GetPersonByIdAsync(Guid tenantId, Guid personId, CancellationToken cancellationToken);

    Task<bool> UserIdExistsAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Guarda el vínculo y su evento en la misma transacción. Solo escribe las columnas que cambiaron
    /// (PLAN-11, regla 13). Lanza <c>PersonConcurrencyConflictException</c> si la persona cambió en paralelo y
    /// <c>UserAlreadyLinkedException</c> si otra persona tomó la cuenta en paralelo (índice único).
    /// </summary>
    Task LinkUserWithOutboxAsync(Person person, PersonAccountLinkedIntegrationEvent integrationEvent, CancellationToken cancellationToken);

    /// <summary>
    /// Quita el vínculo y guarda su evento en la misma transacción. Lanza <c>PersonConcurrencyConflictException</c>
    /// si la persona cambió en paralelo.
    /// </summary>
    Task UnlinkUserWithOutboxAsync(Person person, PersonAccountUnlinkedIntegrationEvent integrationEvent, CancellationToken cancellationToken);

    /// <summary>
    /// Vuelve a leer la persona después de un conflicto de concurrencia, descartando los cambios no guardados.
    /// </summary>
    Task ReloadAsync(Person person, CancellationToken cancellationToken);

    Task UpdatePersonWithOutboxAsync(Person person, PersonUpdatedIntegrationEvent integrationEvent, CancellationToken cancellationToken);

    Task ActivatePersonWithOutboxAsync(Person person, PersonActivatedIntegrationEvent integrationEvent, CancellationToken cancellationToken);

    Task DeactivatePersonWithOutboxAsync(Person person, PersonDeactivatedIntegrationEvent integrationEvent, CancellationToken cancellationToken);
}
