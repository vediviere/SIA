using MigraDoc.DocumentObjectModel;
using SIA.DocumentsService.Application.Interfaces.Documents;
using SIA.DocumentsService.Domain.Documents;

namespace SIA.DocumentsService.Infrastructure.Documents.Templates;

/// <summary>
/// Diseño del oficio. Una versión publicada no se modifica: un cambio de diseño es una versión nueva
/// (ADR-04, secciones 2.3 y 3).
/// </summary>
internal interface IAcademicLoadTemplate
{
    int Version { get; }

    Document Compose(AcademicLoadDocumentData data, DocumentLetterhead letterhead);
}
