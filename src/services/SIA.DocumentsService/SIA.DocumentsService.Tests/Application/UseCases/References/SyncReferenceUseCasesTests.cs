using SIA.DocumentsService.Application.DTOs.References;
using SIA.DocumentsService.Application.UseCases.References;
using SIA.DocumentsService.Domain.References;
using SIA.DocumentsService.Tests.Common.Fakes;
using SIA.DocumentsService.Tests.Domain.References;

namespace SIA.DocumentsService.Tests.Application.UseCases.References;

public sealed class SyncReferenceUseCasesTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly DateTime Earlier = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = new(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task ExecuteAsync_WithNewPerson_ShouldCreateReference()
    {
        var dataStore = new FakeReferenceDataStore();
        var useCase = new SyncPersonReferenceUseCase(dataStore);
        var personId = Guid.NewGuid();

        var applied = await useCase.ExecuteAsync(
            new SyncPersonReferenceCommand(TenantId, personId, "Ana", "López", "Ruiz", "Mtra.", true, Earlier),
            CancellationToken.None);

        Assert.True(applied);
        Assert.Equal(1, dataStore.SaveChangesCount);
        var person = Assert.IsType<PersonReference>(Assert.Single(dataStore.References));
        Assert.Equal(personId, person.Id);
        Assert.Equal(TenantId, person.TenantId);
        Assert.Equal("Ana López Ruiz", person.FullName);
    }

    [Fact]
    public async Task ExecuteAsync_WithExistingPersonAndNewerEvent_ShouldUpdateReference()
    {
        var dataStore = new FakeReferenceDataStore();
        var personId = Guid.NewGuid();
        dataStore.Seed(PersonReference.Create(personId, TenantId, "Ana", "López", "Ruiz", "Lic.", true, Earlier));
        var useCase = new SyncPersonReferenceUseCase(dataStore);

        var applied = await useCase.ExecuteAsync(
            new SyncPersonReferenceCommand(TenantId, personId, "Ana", "López", "Ruiz", "Dra.", true, Later),
            CancellationToken.None);

        Assert.True(applied);
        Assert.Equal(1, dataStore.SaveChangesCount);
        var person = Assert.IsType<PersonReference>(Assert.Single(dataStore.References));
        Assert.Equal("Dra.", person.AcademicDegree);
    }

    [Fact]
    public async Task ExecuteAsync_WithOlderEvent_ShouldNotSave()
    {
        var dataStore = new FakeReferenceDataStore();
        var subjectId = Guid.NewGuid();
        dataStore.Seed(SubjectReference.Create(subjectId, TenantId, "SCD-1001", "Programación Orientada a Objetos", 3, 2, 5, true, Later));
        var useCase = new SyncSubjectReferenceUseCase(dataStore);

        var applied = await useCase.ExecuteAsync(
            new SyncSubjectReferenceCommand(TenantId, subjectId, "SCD-1001", "Programación", 2, 2, 4, true, Earlier),
            CancellationToken.None);

        Assert.False(applied);
        Assert.Equal(0, dataStore.SaveChangesCount);
        var subject = Assert.IsType<SubjectReference>(Assert.Single(dataStore.References));
        Assert.Equal("Programación Orientada a Objetos", subject.Name);
        Assert.Equal(5, subject.Credits);
    }

    [Fact]
    public async Task ExecuteAsync_WithNewTeacher_ShouldLinkPerson()
    {
        var dataStore = new FakeReferenceDataStore();
        var useCase = new SyncTeacherReferenceUseCase(dataStore);
        var teacherId = Guid.NewGuid();
        var personId = Guid.NewGuid();

        await useCase.ExecuteAsync(
            new SyncTeacherReferenceCommand(TenantId, teacherId, personId, "Profesor de Asignatura A", true, Earlier),
            CancellationToken.None);

        var teacher = Assert.IsType<TeacherReference>(Assert.Single(dataStore.References));
        Assert.Equal(teacherId, teacher.Id);
        Assert.Equal(personId, teacher.PersonId);
        Assert.Equal("Profesor de Asignatura A", teacher.ContractType);
    }

    [Fact]
    public async Task ExecuteAsync_WithNewerTeacherEvent_ShouldUpdateContractType()
    {
        var dataStore = new FakeReferenceDataStore();
        var useCase = new SyncTeacherReferenceUseCase(dataStore);
        var teacherId = Guid.NewGuid();
        var personId = Guid.NewGuid();
        await useCase.ExecuteAsync(
            new SyncTeacherReferenceCommand(TenantId, teacherId, personId, "Profesor de Asignatura A", true, Earlier),
            CancellationToken.None);

        var applied = await useCase.ExecuteAsync(
            new SyncTeacherReferenceCommand(TenantId, teacherId, personId, "Profesor de Asignatura B", true, Earlier.AddDays(1)),
            CancellationToken.None);

        Assert.True(applied);
        var teacher = Assert.IsType<TeacherReference>(Assert.Single(dataStore.References));
        Assert.Equal("Profesor de Asignatura B", teacher.ContractType);
    }

    [Fact]
    public async Task ExecuteAsync_WithNewDivisionHead_ShouldKeepProgramAndPerson()
    {
        var dataStore = new FakeReferenceDataStore();
        var useCase = new SyncDivisionHeadReferenceUseCase(dataStore);
        var programId = Guid.NewGuid();
        var personId = Guid.NewGuid();

        await useCase.ExecuteAsync(
            new SyncDivisionHeadReferenceCommand(TenantId, Guid.NewGuid(), programId, personId, true, Earlier),
            CancellationToken.None);

        var divisionHead = Assert.IsType<DivisionHeadReference>(Assert.Single(dataStore.References));
        Assert.Equal(programId, divisionHead.EducationalProgramId);
        Assert.Equal(personId, divisionHead.PersonId);
    }

    [Fact]
    public async Task ExecuteAsync_WithExistingPeriodAndNewerEvent_ShouldUpdateDates()
    {
        var dataStore = new FakeReferenceDataStore();
        var periodId = Guid.NewGuid();
        var data = ReferenceDataTests.CreatePeriodData();
        dataStore.Seed(AcademicPeriodReference.Create(periodId, TenantId, data, true, Earlier));
        var useCase = new SyncAcademicPeriodReferenceUseCase(dataStore);
        var newFinalDate = new DateOnly(2026, 12, 14);

        await useCase.ExecuteAsync(
            new SyncAcademicPeriodReferenceCommand(TenantId, periodId, data with { FinalMinutesSubmissionDate = newFinalDate }, true, Later),
            CancellationToken.None);

        var period = Assert.IsType<AcademicPeriodReference>(Assert.Single(dataStore.References));
        Assert.Equal(newFinalDate, period.FinalMinutesSubmissionDate);
    }

    [Fact]
    public async Task ExecuteAsync_WithNewProgram_ShouldCreateReference()
    {
        var dataStore = new FakeReferenceDataStore();
        var useCase = new SyncEducationalProgramReferenceUseCase(dataStore);

        await useCase.ExecuteAsync(
            new SyncEducationalProgramReferenceCommand(TenantId, Guid.NewGuid(), "ISC", "Ingeniería en Sistemas Computacionales", "Licenciatura", true, Earlier),
            CancellationToken.None);

        var program = Assert.IsType<EducationalProgramReference>(Assert.Single(dataStore.References));
        Assert.Equal("Ingeniería en Sistemas Computacionales", program.Name);
    }
}
