using SIA.DocumentsService.Domain.Documents;
using SIA.DocumentsService.Domain.Entities;
using SIA.DocumentsService.Domain.Enums;

namespace SIA.DocumentsService.Application.DTOs.Documents;

/// <summary>
/// Datos para registrar una versión de un oficio de carga académica. Lo construye el consumidor del evento de
/// carga oficializada a partir del evento y de las copias locales (ADR-04, sección 6). El alcance sale de los
/// identificadores del evento y decide quién puede consultar el oficio (PLAN-09, sección 7).
/// </summary>
public sealed record RegisterAcademicLoadDocumentCommand(
    Guid TenantId,
    string SourceType,
    Guid SourceId,
    DocumentScope Scope,
    AcademicLoadDocumentData Data,
    Guid CorrelationId);

public sealed record RegisteredDocumentDto(Guid DocumentId, int Version, bool IsNewVersion);

/// <summary>
/// Lo que se lee de una versión para regenerar su PDF.
/// </summary>
public sealed record DocumentContentDto(
    Guid DocumentId,
    DocumentType DocumentType,
    int Version,
    string DataSnapshot,
    int TemplateVersion,
    Guid LetterheadId);

public sealed record RenderedDocumentDto(byte[] Content, string FileName)
{
    public const string ContentType = "application/pdf";
}
