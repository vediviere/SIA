using SIA.DocumentsService.Application.DTOs.References;
using SIA.DocumentsService.Application.Interfaces.DataStores;
using SIA.DocumentsService.Domain.References;

namespace SIA.DocumentsService.Application.UseCases.References;

/// <summary>
/// Registra o retira el vínculo entre una persona y su cuenta institucional. Devuelve <c>false</c> si el evento
/// es más antiguo que el aplicado.
/// </summary>
public sealed class SyncPersonAccountReferenceUseCase
{
    private readonly IReferenceDataStore _dataStore;

    public SyncPersonAccountReferenceUseCase(IReferenceDataStore dataStore)
    {
        _dataStore = dataStore;
    }

    public async Task<bool> ExecuteAsync(SyncPersonAccountReferenceCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var account = await _dataStore.FindAsync<PersonAccountReference>(command.PersonId, cancellationToken);

        if (account is null)
        {
            account = PersonAccountReference.Create(
                command.PersonId,
                command.TenantId,
                command.UserId,
                command.IsLinked,
                command.OccurredAtUtc);

            await _dataStore.AddAsync(account, cancellationToken);
        }
        else if (!account.Apply(command.UserId, command.IsLinked, command.OccurredAtUtc))
        {
            return false;
        }

        await _dataStore.SaveChangesAsync(cancellationToken);

        return true;
    }
}
