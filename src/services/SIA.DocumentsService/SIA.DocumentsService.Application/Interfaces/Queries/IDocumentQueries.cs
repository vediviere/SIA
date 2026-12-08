using SIA.DocumentsService.Application.DTOs.Documents;
using SIA.DocumentsService.Contracts.Responses.Documents;

namespace SIA.DocumentsService.Application.Interfaces.Queries;

/// <summary>
/// Lecturas de documentos del tenant actual (ADR-03).
/// </summary>
public interface IDocumentQueries
{
    Task<DocumentContentDto?> GetContentAsync(Guid documentId, CancellationToken cancellationToken);

    Task<DocumentAccessDto?> GetAccessAsync(Guid documentId, CancellationToken cancellationToken);

    /// <summary>
    /// Docentes y programas asociados a la cuenta según las copias locales (vínculo vigente y registros activos).
    /// </summary>
    Task<DocumentAccessScope> GetAccessScopeAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Documentos dentro del alcance, del más reciente al más antiguo.
    /// </summary>
    Task<IReadOnlyList<DocumentResponse>> ListAsync(
        DocumentAccessScope scope,
        Guid? academicPeriodId,
        bool includeSuperseded,
        CancellationToken cancellationToken);
}
