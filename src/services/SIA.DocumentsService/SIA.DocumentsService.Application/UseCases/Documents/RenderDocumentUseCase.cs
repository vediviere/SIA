using SIA.DocumentsService.Application.Common.Exceptions;
using SIA.DocumentsService.Application.DTOs.Documents;
using SIA.DocumentsService.Application.DTOs.Letterheads;
using SIA.DocumentsService.Application.Interfaces.Documents;
using SIA.DocumentsService.Application.Interfaces.Queries;
using SIA.DocumentsService.Domain.Enums;

namespace SIA.DocumentsService.Application.UseCases.Documents;

/// <summary>
/// Regenera el PDF de una versión con su propia foto de datos, su versión de plantilla y su membrete
/// (ADR-04, sección 2). No consulta datos actuales ni otros servicios.
/// La autorización por rol y ámbito (PLAN-09, sección 7) la aplica quien expone la descarga.
/// </summary>
public sealed class RenderDocumentUseCase
{
    private readonly IDocumentQueries _documentQueries;
    private readonly ILetterheadQueries _letterheadQueries;
    private readonly IDocumentDataSerializer _serializer;
    private readonly IAcademicLoadDocumentRenderer _renderer;

    public RenderDocumentUseCase(
        IDocumentQueries documentQueries,
        ILetterheadQueries letterheadQueries,
        IDocumentDataSerializer serializer,
        IAcademicLoadDocumentRenderer renderer)
    {
        _documentQueries = documentQueries;
        _letterheadQueries = letterheadQueries;
        _serializer = serializer;
        _renderer = renderer;
    }

    public async Task<RenderedDocumentDto> ExecuteAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var document = await _documentQueries.GetContentAsync(documentId, cancellationToken)
            ?? throw new DocumentNotFoundException(documentId);

        var header = await _letterheadQueries.GetImageAsync(document.LetterheadId, LetterheadImageKind.Header, cancellationToken)
            ?? throw new DocumentLetterheadMissingException(document.DocumentId, document.LetterheadId);
        var footer = await _letterheadQueries.GetImageAsync(document.LetterheadId, LetterheadImageKind.Footer, cancellationToken);

        var data = _serializer.Deserialize(document.DataSnapshot);
        var pdf = _renderer.Render(data, new DocumentLetterhead(header.Content, footer?.Content), document.TemplateVersion);

        return new RenderedDocumentDto(pdf, BuildFileName(document));
    }

    private static string BuildFileName(DocumentContentDto document)
    {
        var kind = document.DocumentType == DocumentType.AcademicLoadIndividual ? "individual" : "general";

        return $"oficio-carga-academica-{kind}-v{document.Version}.pdf";
    }
}
