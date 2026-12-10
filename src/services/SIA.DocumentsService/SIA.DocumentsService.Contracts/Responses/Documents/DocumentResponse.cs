namespace SIA.DocumentsService.Contracts.Responses.Documents;

/// <summary>
/// Versión de un oficio que el usuario puede consultar (PLAN-09, sección 7). El PDF se descarga por separado.
/// </summary>
/// <param name="DocumentType"><c>AcademicLoadIndividual</c> o <c>AcademicLoadGeneral</c>.</param>
/// <param name="Status"><c>Current</c> o <c>Superseded</c> (histórico).</param>
/// <param name="TeacherId">Docente del oficio individual; <c>null</c> en el general.</param>
public sealed record DocumentResponse(
    Guid DocumentId,
    string DocumentType,
    int Version,
    string Status,
    Guid EducationalProgramId,
    Guid AcademicPeriodId,
    Guid? TeacherId,
    DateTime CreatedAtUtc,
    DateTime? SupersededAtUtc);
