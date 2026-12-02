using SIA.DocumentsService.Application.DTOs.References;
using SIA.DocumentsService.Application.Interfaces.DataStores;
using SIA.DocumentsService.Domain.References;

namespace SIA.DocumentsService.Application.UseCases.References;

/// <summary>
/// Crea o actualiza la copia local de un periodo académico. Devuelve <c>false</c> si el evento es más antiguo que el aplicado.
/// </summary>
public sealed class SyncAcademicPeriodReferenceUseCase
{
    private readonly IReferenceDataStore _dataStore;

    public SyncAcademicPeriodReferenceUseCase(IReferenceDataStore dataStore)
    {
        _dataStore = dataStore;
    }

    public async Task<bool> ExecuteAsync(SyncAcademicPeriodReferenceCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var period = await _dataStore.FindAsync<AcademicPeriodReference>(command.AcademicPeriodId, cancellationToken);

        if (period is null)
        {
            period = AcademicPeriodReference.Create(
                command.AcademicPeriodId,
                command.TenantId,
                command.Data,
                command.IsActive,
                command.OccurredAtUtc);

            await _dataStore.AddAsync(period, cancellationToken);
        }
        else if (!period.Apply(command.Data, command.IsActive, command.OccurredAtUtc))
        {
            return false;
        }

        await _dataStore.SaveChangesAsync(cancellationToken);

        return true;
    }
}
