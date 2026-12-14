namespace SIA.TeacherBff.Clients.Documents;

/// <summary>
/// Oficio tal como lo devuelve <c>GET api/documents/me</c> de DocumentsService.
/// </summary>
public sealed record DocumentDto(
    Guid DocumentId,
    string DocumentType,
    int Version,
    string Status,
    Guid EducationalProgramId,
    Guid AcademicPeriodId,
    Guid? TeacherId,
    DateTime CreatedAtUtc,
    DateTime? SupersededAtUtc);

/// <summary>
/// PDF generado por DocumentsService al descargar una versión del oficio.
/// </summary>
public sealed record DocumentFileDto(byte[] Content, string ContentType, string FileName);
