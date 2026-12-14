using SIA.DocumentsService.Domain.Documents;
using SIA.DocumentsService.Domain.Entities;
using SIA.DocumentsService.Domain.Enums;

namespace SIA.DocumentsService.Tests.Common;

internal static class SampleDocumentData
{
    public static readonly Guid ProgramId = Guid.Parse("6f3c2a1e-0d6b-4b5e-9a51-1c2d3e4f5a61");
    public static readonly Guid PeriodId = Guid.Parse("7a4d3b2f-1e7c-4c6f-8b62-2d3e4f5a6b72");
    public static readonly Guid TeacherId = Guid.Parse("8b5e4c30-2f8d-4d70-9c73-3e4f5a6b7c83");

    /// <summary>
    /// Alcance de prueba coherente con el tipo: el individual lleva docente y el general no.
    /// </summary>
    public static DocumentScope ScopeFor(DocumentType documentType)
    {
        return documentType == DocumentType.AcademicLoadIndividual
            ? new DocumentScope(ProgramId, PeriodId, TeacherId)
            : new DocumentScope(ProgramId, PeriodId, null);
    }

    public static readonly DocumentPeriodData Period = new(
        "2026-2",
        "Agosto-Diciembre 2026",
        new DateOnly(2026, 8, 10),
        new DateOnly(2026, 12, 18),
        new DateOnly(2026, 8, 28),
        new DateOnly(2026, 9, 25),
        new DateOnly(2026, 10, 30),
        new DateOnly(2026, 11, 27),
        new DateOnly(2026, 12, 11));

    public static AcademicLoadDocumentData Individual()
    {
        const string teacher = "Ana María Núñez López";

        return AcademicLoadDocumentData.Create(
            DocumentType.AcademicLoadIndividual,
            new DateOnly(2026, 8, 5),
            new InstitutionData("Instituto Tecnológico de Ejemplo", "Ciudad de México"),
            Period,
            new EducationalProgramData("ISC", "Ingeniería en Sistemas Computacionales"),
            new PersonData("José Íñiguez Peña", "Dr."),
            new PersonData(teacher, "Mtra."),
            "JDISC/001/2026",
            "Profesor de Asignatura B",
            [
                new SubjectAssignmentData(teacher, "SCD-1020", "Programación Orientada a Objetos", "3A", 3, 2, 5),
                new SubjectAssignmentData(teacher, "AED-1026", "Estructura de Datos", "3B", 2, 3, 5),
                new SubjectAssignmentData(teacher, "SCA-1025", "Taller de Bases de Datos", "5A", 0, 4, 4)
            ],
            [new SupportActivityData(teacher, "Tutoría grupal", 4, "Grupo 3A; reporte mensual.")]);
    }

    public static AcademicLoadDocumentData General()
    {
        return AcademicLoadDocumentData.Create(
            DocumentType.AcademicLoadGeneral,
            new DateOnly(2026, 8, 5),
            new InstitutionData("Instituto Tecnológico de Ejemplo", "Ciudad de México"),
            Period,
            new EducationalProgramData("ISC", "Ingeniería en Sistemas Computacionales"),
            new PersonData("José Íñiguez Peña", "Dr."),
            null,
            null,
            null,
            [
                new SubjectAssignmentData("Ana María Núñez López", "SCD-1020", "Programación Orientada a Objetos", "3A", 3, 2, 5),
                new SubjectAssignmentData("Luis Peña Ortiz", "ACF-0902", "Cálculo Integral", "3A", 3, 2, 5),
                new SubjectAssignmentData("Ana María Núñez López", "AED-1026", "Estructura de Datos", "3B", 2, 3, 5)
            ],
            [
                new SupportActivityData("Ana María Núñez López", "Tutoría grupal", 4, null),
                new SupportActivityData("Luis Peña Ortiz", "Residencia Profesional", 2, "Dos residentes")
            ]);
    }
}
