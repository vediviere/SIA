namespace SIA.TeacherBff.Contracts.Documents;

/// <summary>
/// Oficio individual de carga académica del docente autenticado.
/// </summary>
public sealed record TeacherDocumentResponse(
    Guid DocumentId,
    int Version,
    string Status,
    Guid EducationalProgramId,
    Guid AcademicPeriodId,
    DateTime CreatedAtUtc,
    DateTime? SupersededAtUtc);
