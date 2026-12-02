namespace SIA.DocumentsService.Domain.Enums;

/// <summary>
/// Documentos oficiales que administra DocumentsService (PLAN-09).
/// </summary>
public enum DocumentType
{
    /// <summary>Carga académica individual de un docente, programa y periodo.</summary>
    AcademicLoadIndividual = 1,

    /// <summary>Concentrado de carga académica de un programa educativo y periodo.</summary>
    AcademicLoadGeneral = 2
}
