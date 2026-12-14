using MigraDoc.Rendering;
using SIA.DocumentsService.Application.Interfaces.Documents;
using SIA.DocumentsService.Domain.Documents;
using SIA.DocumentsService.Infrastructure.Documents.Fonts;
using SIA.DocumentsService.Infrastructure.Documents.Templates;

namespace SIA.DocumentsService.Infrastructure.Documents;

/// <summary>
/// Genera el PDF con PDFsharp-MigraDoc 6.2.4 (ADR-04, sección 7). Cada versión de plantilla se conserva para
/// regenerar los documentos que la usaron (ADR-04, sección 2.3).
/// </summary>
public sealed class MigraDocAcademicLoadRenderer : IAcademicLoadDocumentRenderer
{
    private readonly IReadOnlyDictionary<int, IAcademicLoadTemplate> _templates;

    public MigraDocAcademicLoadRenderer()
        : this([new AcademicLoadTemplateV1(), new AcademicLoadTemplateV2()])
    {
    }

    internal MigraDocAcademicLoadRenderer(IEnumerable<IAcademicLoadTemplate> templates)
    {
        _templates = templates.ToDictionary(template => template.Version);
        CurrentTemplateVersion = _templates.Keys.Max();
    }

    public int CurrentTemplateVersion { get; }

    public byte[] Render(AcademicLoadDocumentData data, DocumentLetterhead letterhead, int templateVersion)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(letterhead);

        if (!_templates.TryGetValue(templateVersion, out var template))
        {
            throw new ArgumentOutOfRangeException(nameof(templateVersion), $"No existe la versión {templateVersion} de la plantilla del oficio.");
        }

        DocumentFonts.EnsureConfigured();

        // Un documento de MigraDoc solo se puede generar una vez; se arma uno nuevo en cada llamada.
        var document = template.Compose(data, letterhead);
        var renderer = new PdfDocumentRenderer { Document = document };
        renderer.RenderDocument();

        using var output = new MemoryStream();
        renderer.PdfDocument.Save(output, closeStream: false);

        return output.ToArray();
    }
}
