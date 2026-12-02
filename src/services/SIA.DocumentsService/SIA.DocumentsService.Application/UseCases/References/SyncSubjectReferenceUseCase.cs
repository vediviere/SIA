using SIA.DocumentsService.Application.DTOs.References;
using SIA.DocumentsService.Application.Interfaces.DataStores;
using SIA.DocumentsService.Domain.References;

namespace SIA.DocumentsService.Application.UseCases.References;

/// <summary>
/// Crea o actualiza la copia local de una asignatura. Devuelve <c>false</c> si el evento es más antiguo que el aplicado.
/// </summary>
public sealed class SyncSubjectReferenceUseCase
{
    private readonly IReferenceDataStore _dataStore;

    public SyncSubjectReferenceUseCase(IReferenceDataStore dataStore)
    {
        _dataStore = dataStore;
    }

    public async Task<bool> ExecuteAsync(SyncSubjectReferenceCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var subject = await _dataStore.FindAsync<SubjectReference>(command.SubjectId, cancellationToken);

        if (subject is null)
        {
            subject = SubjectReference.Create(
                command.SubjectId,
                command.TenantId,
                command.Code,
                command.Name,
                command.TheoryHours,
                command.PracticeHours,
                command.Credits,
                command.IsActive,
                command.OccurredAtUtc);

            await _dataStore.AddAsync(subject, cancellationToken);
        }
        else if (!subject.Apply(
            command.Code,
            command.Name,
            command.TheoryHours,
            command.PracticeHours,
            command.Credits,
            command.IsActive,
            command.OccurredAtUtc))
        {
            return false;
        }

        await _dataStore.SaveChangesAsync(cancellationToken);

        return true;
    }
}
