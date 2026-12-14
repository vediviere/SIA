using SIA.DocumentsService.Application.DTOs.References;
using SIA.DocumentsService.Application.Interfaces.DataStores;
using SIA.DocumentsService.Domain.References;

namespace SIA.DocumentsService.Application.UseCases.References;

/// <summary>
/// Crea o actualiza la copia local de un docente. Devuelve <c>false</c> si el evento es más antiguo que el aplicado.
/// </summary>
public sealed class SyncTeacherReferenceUseCase
{
    private readonly IReferenceDataStore _dataStore;

    public SyncTeacherReferenceUseCase(IReferenceDataStore dataStore)
    {
        _dataStore = dataStore;
    }

    public async Task<bool> ExecuteAsync(SyncTeacherReferenceCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var teacher = await _dataStore.FindAsync<TeacherReference>(command.TeacherId, cancellationToken);

        if (teacher is null)
        {
            teacher = TeacherReference.Create(
                command.TeacherId,
                command.TenantId,
                command.PersonId,
                command.ContractType,
                command.IsActive,
                command.OccurredAtUtc);

            await _dataStore.AddAsync(teacher, cancellationToken);
        }
        else if (!teacher.Apply(command.PersonId, command.ContractType, command.IsActive, command.OccurredAtUtc))
        {
            return false;
        }

        await _dataStore.SaveChangesAsync(cancellationToken);

        return true;
    }
}
