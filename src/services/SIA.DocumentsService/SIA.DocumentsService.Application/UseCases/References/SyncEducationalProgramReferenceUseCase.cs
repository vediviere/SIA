using SIA.DocumentsService.Application.DTOs.References;
using SIA.DocumentsService.Application.Interfaces.DataStores;
using SIA.DocumentsService.Domain.References;

namespace SIA.DocumentsService.Application.UseCases.References;

/// <summary>
/// Crea o actualiza la copia local de un programa educativo. Devuelve <c>false</c> si el evento es más antiguo que el aplicado.
/// </summary>
public sealed class SyncEducationalProgramReferenceUseCase
{
    private readonly IReferenceDataStore _dataStore;

    public SyncEducationalProgramReferenceUseCase(IReferenceDataStore dataStore)
    {
        _dataStore = dataStore;
    }

    public async Task<bool> ExecuteAsync(SyncEducationalProgramReferenceCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var program = await _dataStore.FindAsync<EducationalProgramReference>(command.EducationalProgramId, cancellationToken);

        if (program is null)
        {
            program = EducationalProgramReference.Create(
                command.EducationalProgramId,
                command.TenantId,
                command.Code,
                command.Name,
                command.Level,
                command.IsActive,
                command.OccurredAtUtc);

            await _dataStore.AddAsync(program, cancellationToken);
        }
        else if (!program.Apply(command.Code, command.Name, command.Level, command.IsActive, command.OccurredAtUtc))
        {
            return false;
        }

        await _dataStore.SaveChangesAsync(cancellationToken);

        return true;
    }
}
