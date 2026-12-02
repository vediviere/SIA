using SIA.DocumentsService.Domain.Documents;
using SIA.DocumentsService.Domain.Enums;

namespace SIA.DocumentsService.Tests.Common;

internal static class SampleDocumentData
{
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
