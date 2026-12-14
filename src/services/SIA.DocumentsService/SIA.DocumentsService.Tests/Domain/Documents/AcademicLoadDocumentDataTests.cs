using SIA.DocumentsService.Domain.Documents;
using SIA.DocumentsService.Domain.Enums;
using SIA.DocumentsService.Tests.Common;

namespace SIA.DocumentsService.Tests.Domain.Documents;

public sealed class AcademicLoadDocumentDataTests
{
    private static readonly InstitutionData Institution = new("Instituto", "CDMX");
    private static readonly EducationalProgramData Program = new("ISC", "Sistemas");
    private static readonly PersonData DivisionHead = new("José Peña", "Dr.");

    [Fact]
    public void CalculateTotals_ShouldFollowPlan09Rules()
    {
        var totals = SampleDocumentData.Individual().CalculateTotals();

        Assert.Equal(5, totals.TheoryHours);
        Assert.Equal(9, totals.PracticeHours);
        Assert.Equal(14, totals.FaceToFaceHours);
        Assert.Equal(4, totals.SupportHours);
        Assert.Equal(18, totals.TotalHours);
        // Los créditos se informan aparte y no se suman a las horas.
        Assert.Equal(14, totals.Credits);
        Assert.Equal(3, totals.Groups);
        Assert.Equal(1, totals.Teachers);
    }

    [Fact]
    public void CalculateTotals_InGeneralDocument_ShouldCountDistinctTeachersAndGroups()
    {
        var totals = SampleDocumentData.General().CalculateTotals();

        Assert.Equal(2, totals.Groups);
        Assert.Equal(3, totals.Subjects);
        Assert.Equal(2, totals.Teachers);
        Assert.Equal(6, totals.SupportHours);
    }

    [Fact]
    public void Create_IndividualWithoutTeacher_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() => Create(DocumentType.AcademicLoadIndividual, teacher: null));
    }

    [Fact]
    public void Create_GeneralWithTeacher_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() => Create(DocumentType.AcademicLoadGeneral, new PersonData("Ana", "")));
    }

    [Fact]
    public void Create_WithoutSubjectsNorActivities_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() => AcademicLoadDocumentData.Create(
            DocumentType.AcademicLoadGeneral, new DateOnly(2026, 8, 5), Institution, SampleDocumentData.Period, Program, DivisionHead, null, null, null, [], []));
    }

    [Theory]
    [InlineData(null, "Base")]
    [InlineData(" ", "Base")]
    [InlineData("JDISC/001/2026", null)]
    [InlineData("JDISC/001/2026", " ")]
    public void Create_IndividualWithoutLetterNumberOrContractType_ShouldThrow(string? letterNumber, string? contractType)
    {
        Assert.Throws<ArgumentException>(() =>
            Create(DocumentType.AcademicLoadIndividual, new PersonData("Ana", ""), letterNumber, contractType));
    }

    [Fact]
    public void Create_GeneralWithLetterNumber_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() => Create(DocumentType.AcademicLoadGeneral, teacher: null, letterNumber: "JDISC/001/2026"));
    }

    [Fact]
    public void SubjectAssignment_WithNegativeHours_ShouldThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SubjectAssignmentData("Ana", "X-1", "Materia", "3A", -1, 0, 0));
    }

    [Fact]
    public void Person_DisplayName_ShouldIncludeDegreeWhenPresent()
    {
        Assert.Equal("Mtra. Ana López", new PersonData("Ana López", "Mtra.").DisplayName);
        Assert.Equal("Ana López", new PersonData("Ana López", "").DisplayName);
    }

    private static AcademicLoadDocumentData Create(
        DocumentType type,
        PersonData? teacher,
        string? letterNumber = null,
        string? contractType = null)
    {
        return AcademicLoadDocumentData.Create(
            type,
            new DateOnly(2026, 8, 5),
            Institution,
            SampleDocumentData.Period,
            Program,
            DivisionHead,
            teacher,
            letterNumber,
            contractType,
            [new SubjectAssignmentData("Ana", "X-1", "Materia", "3A", 3, 2, 5)],
            []);
    }
}
