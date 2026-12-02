using SIA.DocumentsService.Domain.Entities;
using SIA.DocumentsService.Domain.Enums;

namespace SIA.DocumentsService.Application.Interfaces.DataStores;

/// <summary>
/// Escritura de documentos del tenant actual (ADR-03).
/// </summary>
public interface IDocumentDataStore
{
    /// <summary>
    /// Versión vigente del documento de ese tipo para el recurso de origen, para crear la siguiente.
    /// </summary>
    Task<Document?> GetCurrentAsync(DocumentType documentType, string sourceType, Guid sourceId, CancellationToken cancellationToken);

    Task AddAsync(Document document, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
