using SIA.DocumentsService.Application.DTOs.References;
using SIA.DocumentsService.Application.Interfaces.DataStores;
using SIA.DocumentsService.Domain.References;

namespace SIA.DocumentsService.Application.UseCases.References;

/// <summary>
/// Crea o actualiza la copia local de un Jefe de División. Devuelve <c>false</c> si el evento es más antiguo que el aplicado.
/// </summary>
public sealed class SyncDivisionHeadReferenceUseCase
{
    private readonly IReferenceDataStore _dataStore;

    public SyncDivisionHeadReferenceUseCase(IReferenceDataStore dataStore)
    {
        _dataStore = dataStore;
    }

    public async Task<bool> ExecuteAsync(SyncDivisionHeadReferenceCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var divisionHead = await _dataStore.FindAsync<DivisionHeadReference>(command.DivisionHeadId, cancellationToken);

        if (divisionHead is null)
        {
            divisionHead = DivisionHeadReference.Create(
                command.DivisionHeadId,
                command.TenantId,
                command.EducationalProgramId,
                command.PersonId,
                command.IsActive,
                command.OccurredAtUtc);

            await _dataStore.AddAsync(divisionHead, cancellationToken);
        }
        else if (!divisionHead.Apply(command.EducationalProgramId, command.PersonId, command.IsActive, command.OccurredAtUtc))
        {
            return false;
        }

        await _dataStore.SaveChangesAsync(cancellationToken);

        return true;
    }
}
