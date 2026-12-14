using SIA.DocumentsService.Domain.Enums;

namespace SIA.DocumentsService.Domain.Entities;

/// <summary>
/// A quién corresponde un oficio, para aplicar los permisos de consulta del PLAN-09 (sección 7): el programa y el
/// periodo de la carga y, en el oficio individual, el docente. Son identificadores de los servicios de origen y no
/// cambian entre versiones del mismo documento.
/// </summary>
public sealed record DocumentScope
{
    public DocumentScope(Guid educationalProgramId, Guid academicPeriodId, Guid? teacherId)
    {
        if (educationalProgramId == Guid.Empty)
        {
            throw new ArgumentException("El programa educativo del documento es obligatorio.", nameof(educationalProgramId));
        }

        if (academicPeriodId == Guid.Empty)
        {
            throw new ArgumentException("El periodo académico del documento es obligatorio.", nameof(academicPeriodId));
        }

        if (teacherId == Guid.Empty)
        {
            throw new ArgumentException("El docente del documento no es válido.", nameof(teacherId));
        }

        EducationalProgramId = educationalProgramId;
        AcademicPeriodId = academicPeriodId;
        TeacherId = teacherId;
    }

    public Guid EducationalProgramId { get; }

    public Guid AcademicPeriodId { get; }

    /// <summary>
    /// Docente del oficio individual; <c>null</c> en el general.
    /// </summary>
    public Guid? TeacherId { get; }

    internal void EnsureMatches(DocumentType documentType)
    {
        if (documentType == DocumentType.AcademicLoadIndividual && TeacherId is null)
        {
            throw new ArgumentException("El oficio individual requiere el docente.", "scope");
        }

        if (documentType == DocumentType.AcademicLoadGeneral && TeacherId is not null)
        {
            throw new ArgumentException("El oficio general no se dirige a un docente.", "scope");
        }
    }
}
