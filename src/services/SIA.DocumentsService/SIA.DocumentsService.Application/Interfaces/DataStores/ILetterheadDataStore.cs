using SIA.DocumentsService.Domain.Entities;

namespace SIA.DocumentsService.Application.Interfaces.DataStores;

/// <summary>
/// Escritura de membretes del tenant actual (ADR-03).
/// </summary>
public interface ILetterheadDataStore
{
    Task<bool> ExistsWithValidFromAsync(DateOnly validFrom, CancellationToken cancellationToken);

    /// <summary>
    /// Guarda el membrete. Lanza <c>DuplicateLetterheadException</c> si otra solicitud registró la misma fecha de vigencia.
    /// </summary>
    Task AddAsync(Letterhead letterhead, CancellationToken cancellationToken);
}
