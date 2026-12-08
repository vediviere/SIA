using SIA.DocumentsService.Domain.Enums;

namespace SIA.DocumentsService.Application.DTOs.Documents;

/// <summary>
/// Usuario que consulta documentos: su cuenta (`sub`) y los roles del token que dan acceso (PLAN-09, sección 7).
/// </summary>
public sealed record DocumentViewer(Guid UserId, bool IsTeacher, bool IsDivisionHead);

/// <summary>
/// Lo que el usuario puede ver: los oficios individuales de sus docentes y los oficios de los programas que
/// tiene asociados como Jefe de División. Se resuelve con las copias locales (cuenta → persona → docente o
/// Jefe de División), sin llamar a otros servicios.
/// </summary>
public sealed record DocumentAccessScope(IReadOnlyCollection<Guid> TeacherIds, IReadOnlyCollection<Guid> EducationalProgramIds)
{
    public static DocumentAccessScope None { get; } = new([], []);

    public bool IsEmpty => TeacherIds.Count == 0 && EducationalProgramIds.Count == 0;

    /// <summary>
    /// Deja solo lo que permiten los roles del token: un docente sin el rol <c>Teacher</c> no ve sus oficios por
    /// esa vía, y una persona registrada como Jefe de División sin el rol <c>DivisionHead</c> tampoco.
    /// </summary>
    public DocumentAccessScope RestrictTo(DocumentViewer viewer)
    {
        return new DocumentAccessScope(
            viewer.IsTeacher ? TeacherIds : [],
            viewer.IsDivisionHead ? EducationalProgramIds : []);
    }

    /// <summary>
    /// PLAN-09, RF-09 a RF-12: el docente ve solo su oficio individual; el Jefe de División ve los individuales y
    /// generales de sus programas.
    /// </summary>
    public bool CanView(DocumentType documentType, Guid educationalProgramId, Guid? teacherId)
    {
        if (EducationalProgramIds.Contains(educationalProgramId))
        {
            return true;
        }

        return documentType == DocumentType.AcademicLoadIndividual
            && teacherId is { } owner
            && TeacherIds.Contains(owner);
    }
}

/// <summary>
/// Datos de un documento necesarios para decidir si el usuario puede descargarlo.
/// </summary>
public sealed record DocumentAccessDto(Guid DocumentId, DocumentType DocumentType, Guid EducationalProgramId, Guid? TeacherId);
