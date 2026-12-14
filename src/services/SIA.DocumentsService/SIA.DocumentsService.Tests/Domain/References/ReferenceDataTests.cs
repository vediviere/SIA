using SIA.DocumentsService.Domain.References;

namespace SIA.DocumentsService.Tests.Domain.References;

public sealed class ReferenceDataTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly DateTime Earlier = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = new(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void PersonReference_Create_ShouldTrimAndComposeFullName()
    {
        var person = PersonReference.Create(Guid.NewGuid(), TenantId, " Ana ", " López ", " Ruiz ", " Mtra. ", true, Earlier);

        Assert.Equal("Ana López Ruiz", person.FullName);
        Assert.Equal("Mtra.", person.AcademicDegree);
        Assert.True(person.IsActive);
        Assert.Equal(Earlier, person.SourceOccurredAtUtc);
    }

    [Fact]
    public void PersonReference_WithoutMaternalLastName_ShouldOmitItFromFullName()
    {
        var person = PersonReference.Create(Guid.NewGuid(), TenantId, "Ana", "López", "", "", true, Earlier);

        Assert.Equal("Ana López", person.FullName);
    }

    [Fact]
    public void Apply_WithNewerEvent_ShouldUpdateData()
    {
        var person = PersonReference.Create(Guid.NewGuid(), TenantId, "Ana", "López", "Ruiz", "Lic.", true, Earlier);

        var applied = person.Apply("Ana María", "López", "Ruiz", "Mtra.", false, Later);

        Assert.True(applied);
        Assert.Equal("Ana María López Ruiz", person.FullName);
        Assert.Equal("Mtra.", person.AcademicDegree);
        Assert.False(person.IsActive);
        Assert.Equal(Later, person.SourceOccurredAtUtc);
    }

    [Fact]
    public void Apply_WithOlderEvent_ShouldBeIgnored()
    {
        var person = PersonReference.Create(Guid.NewGuid(), TenantId, "Ana María", "López", "Ruiz", "Mtra.", true, Later);

        var applied = person.Apply("Ana", "López", "Ruiz", "Lic.", false, Earlier);

        Assert.False(applied);
        Assert.Equal("Ana María López Ruiz", person.FullName);
        Assert.True(person.IsActive);
        Assert.Equal(Later, person.SourceOccurredAtUtc);
    }

    [Fact]
    public void Apply_WithInvalidData_ShouldThrowWithoutChangingTheReference()
    {
        var person = PersonReference.Create(Guid.NewGuid(), TenantId, "Ana", "López", "Ruiz", "Lic.", true, Earlier);

        Assert.Throws<ArgumentException>(() => person.Apply("Ana María", " ", "Ruiz", "Mtra.", true, Later));

        Assert.Equal("Ana López Ruiz", person.FullName);
        Assert.Equal(Earlier, person.SourceOccurredAtUtc);
    }

    [Fact]
    public void Create_WithoutTenant_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() =>
            PersonReference.Create(Guid.NewGuid(), Guid.Empty, "Ana", "López", "Ruiz", "", true, Earlier));
    }

    [Fact]
    public void Create_WithoutId_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() =>
            EducationalProgramReference.Create(Guid.Empty, TenantId, "ISC", "Ingeniería en Sistemas", "Licenciatura", true, Earlier));
    }

    [Fact]
    public void TeacherReference_WithoutPerson_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() => TeacherReference.Create(Guid.NewGuid(), TenantId, Guid.Empty, "Base", true, Earlier));
    }

    [Fact]
    public void TeacherReference_WithoutContractType_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() => TeacherReference.Create(Guid.NewGuid(), TenantId, Guid.NewGuid(), " ", true, Earlier));
    }

    [Fact]
    public void TeacherReference_WithOlderEvent_ShouldKeepContractType()
    {
        var personId = Guid.NewGuid();
        var teacher = TeacherReference.Create(Guid.NewGuid(), TenantId, personId, "Profesor de Asignatura B", true, Earlier);

        var applied = teacher.Apply(personId, "Profesor de Asignatura A", true, Earlier.AddDays(-1));

        Assert.False(applied);
        Assert.Equal("Profesor de Asignatura B", teacher.ContractType);
    }

    [Fact]
    public void DivisionHeadReference_WithoutProgram_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() =>
            DivisionHeadReference.Create(Guid.NewGuid(), TenantId, Guid.Empty, Guid.NewGuid(), true, Earlier));
    }

    [Fact]
    public void SubjectReference_WithNegativeHours_ShouldThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            SubjectReference.Create(Guid.NewGuid(), TenantId, "SCD-1001", "Programación", -1, 2, 5, true, Earlier));
    }

    [Fact]
    public void SubjectReference_WithTooLongName_ShouldThrow()
    {
        var name = new string('a', SubjectReference.NameMaxLength + 1);

        Assert.Throws<ArgumentException>(() =>
            SubjectReference.Create(Guid.NewGuid(), TenantId, "SCD-1001", name, 3, 2, 5, true, Earlier));
    }

    [Fact]
    public void AcademicPeriodReference_WithEndBeforeStart_ShouldThrow()
    {
        var data = CreatePeriodData() with { EndDate = new DateOnly(2026, 7, 1) };

        Assert.Throws<ArgumentException>(() => AcademicPeriodReference.Create(Guid.NewGuid(), TenantId, data, true, Earlier));
    }

    [Fact]
    public void AcademicPeriodReference_Create_ShouldKeepDocumentDates()
    {
        var period = AcademicPeriodReference.Create(Guid.NewGuid(), TenantId, CreatePeriodData(), true, Earlier);

        Assert.Equal("Agosto-Diciembre 2026", period.Name);
        Assert.Equal(new DateOnly(2026, 8, 28), period.PlanningSubmissionDate);
        Assert.Equal(new DateOnly(2026, 12, 11), period.FinalMinutesSubmissionDate);
    }

    internal static AcademicPeriodData CreatePeriodData()
    {
        return new AcademicPeriodData(
            "2026-2",
            "Agosto-Diciembre 2026",
            new DateOnly(2026, 8, 10),
            new DateOnly(2026, 12, 18),
            new DateOnly(2026, 8, 28),
            new DateOnly(2026, 9, 25),
            new DateOnly(2026, 10, 30),
            new DateOnly(2026, 11, 27),
            new DateOnly(2026, 12, 11));
    }
}
