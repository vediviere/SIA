using SIA.DocumentsService.Application.DTOs.References;
using SIA.DocumentsService.Application.Interfaces.DataStores;
using SIA.DocumentsService.Domain.References;

namespace SIA.DocumentsService.Application.UseCases.References;

/// <summary>
/// Crea o actualiza la copia local de una persona. Devuelve <c>false</c> si el evento es más antiguo que el aplicado.
/// </summary>
public sealed class SyncPersonReferenceUseCase
{
    private readonly IReferenceDataStore _dataStore;

    public SyncPersonReferenceUseCase(IReferenceDataStore dataStore)
    {
        _dataStore = dataStore;
    }

    public async Task<bool> ExecuteAsync(SyncPersonReferenceCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var person = await _dataStore.FindAsync<PersonReference>(command.PersonId, cancellationToken);

        if (person is null)
        {
            person = PersonReference.Create(
                command.PersonId,
                command.TenantId,
                command.FirstName,
                command.PaternalLastName,
                command.MaternalLastName,
                command.AcademicDegree,
                command.IsActive,
                command.OccurredAtUtc);

            await _dataStore.AddAsync(person, cancellationToken);
        }
        else if (!person.Apply(
            command.FirstName,
            command.PaternalLastName,
            command.MaternalLastName,
            command.AcademicDegree,
            command.IsActive,
            command.OccurredAtUtc))
        {
            return false;
        }

        await _dataStore.SaveChangesAsync(cancellationToken);

        return true;
    }
}
