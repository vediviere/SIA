using SIA.DocumentsService.Application.DTOs.Documents;

namespace SIA.DocumentsService.Application.Interfaces.Queries;

/// <summary>
/// Lecturas de documentos del tenant actual (ADR-03).
/// </summary>
public interface IDocumentQueries
{
    Task<DocumentContentDto?> GetContentAsync(Guid documentId, CancellationToken cancellationToken);
}
