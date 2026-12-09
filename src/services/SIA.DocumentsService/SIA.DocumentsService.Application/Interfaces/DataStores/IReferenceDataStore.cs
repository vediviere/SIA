using SIA.DocumentsService.Domain.References;

namespace SIA.DocumentsService.Application.Interfaces.DataStores;

/// <summary>
/// Escritura de las copias locales de datos de referencia. Opera siempre sobre el tenant actual (ADR-03).
/// </summary>
public interface IReferenceDataStore
{
    Task<TReference?> FindAsync<TReference>(Guid id, CancellationToken cancellationToken)
        where TReference : ReferenceData;

    Task AddAsync<TReference>(TReference reference, CancellationToken cancellationToken)
        where TReference : ReferenceData;

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
