using SIA.DocumentsService.Domain.Documents;

namespace SIA.DocumentsService.Application.Interfaces.Documents;

/// <summary>
/// Genera el PDF de un oficio de carga académica a partir de su foto de datos y del membrete vigente en su fecha
/// (ADR-04). La librería concreta vive en Infrastructure (ADR-04, sección 7).
/// </summary>
public interface IAcademicLoadDocumentRenderer
{
    /// <summary>
    /// Versión de plantilla con la que se generan los documentos nuevos.
    /// </summary>
    int CurrentTemplateVersion { get; }

    /// <summary>
    /// Genera el PDF con la plantilla indicada. Un documento siempre se regenera con la versión con la que se emitió
    /// (ADR-04, sección 2.3). Lanza <see cref="ArgumentOutOfRangeException"/> si la versión no existe.
    /// </summary>
    byte[] Render(AcademicLoadDocumentData data, DocumentLetterhead letterhead, int templateVersion);
}

/// <summary>
/// Imágenes del membrete vigente en la fecha del documento.
/// </summary>
public sealed record DocumentLetterhead(byte[] HeaderImage, byte[]? FooterImage);
