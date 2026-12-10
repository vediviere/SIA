using SIA.DocumentsService.Application.Common.Exceptions;
using SIA.DocumentsService.Application.DTOs.Documents;
using SIA.DocumentsService.Application.Interfaces.Queries;

namespace SIA.DocumentsService.Application.UseCases.Documents;

/// <summary>
/// Descarga el PDF de una versión si el usuario puede consultarla (PLAN-09, sección 7). Si no puede, responde
/// igual que si no existiera, para no revelar documentos ajenos.
/// </summary>
public sealed class DownloadDocumentUseCase
{
    private readonly IDocumentQueries _queries;
    private readonly RenderDocumentUseCase _renderUseCase;

    public DownloadDocumentUseCase(IDocumentQueries queries, RenderDocumentUseCase renderUseCase)
    {
        _queries = queries;
        _renderUseCase = renderUseCase;
    }

    public async Task<RenderedDocumentDto> ExecuteAsync(DocumentViewer viewer, Guid documentId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(viewer);

        var document = await _queries.GetAccessAsync(documentId, cancellationToken)
            ?? throw new DocumentNotFoundException(documentId);

        var scope = viewer.IsTeacher || viewer.IsDivisionHead
            ? (await _queries.GetAccessScopeAsync(viewer.UserId, cancellationToken)).RestrictTo(viewer)
            : DocumentAccessScope.None;

        if (!scope.CanView(document.DocumentType, document.EducationalProgramId, document.TeacherId))
        {
            throw new DocumentNotFoundException(documentId);
        }

        return await _renderUseCase.ExecuteAsync(documentId, cancellationToken);
    }
}
