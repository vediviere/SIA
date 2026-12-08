using SIA.DocumentsService.Application.Common.Exceptions;
using SIA.DocumentsService.Application.DTOs.Documents;
using SIA.DocumentsService.Application.DTOs.Letterheads;
using SIA.DocumentsService.Application.UseCases.Documents;
using SIA.DocumentsService.Domain.Entities;
using SIA.DocumentsService.Domain.Enums;
using SIA.DocumentsService.Infrastructure.Documents;
using SIA.DocumentsService.Tests.Common;
using SIA.DocumentsService.Tests.Common.Fakes;

namespace SIA.DocumentsService.Tests.Application.UseCases.Documents;

/// <summary>
/// Permisos de consulta y descarga del PLAN-09, sección 7: el docente solo ve su oficio individual y el Jefe de
/// División los oficios de los programas que tiene asociados.
/// </summary>
public sealed class DocumentAccessUseCasesTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ProgramA = Guid.NewGuid();
    private static readonly Guid ProgramB = Guid.NewGuid();
    private static readonly Guid Period = Guid.NewGuid();
    private static readonly Guid TeacherA = Guid.NewGuid();
    private static readonly Guid TeacherB = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 8, 5, 15, 0, 0, DateTimeKind.Utc);

    private readonly FakeDocumentDataStore _documents = new();
    private readonly FakeLetterheadQueries _letterheads = new();
    private readonly FakeDocumentRenderer _renderer = new();
    private readonly DocumentDataJsonSerializer _serializer = new();
    private readonly Guid _letterheadId = Guid.NewGuid();

    private readonly Document _individualA;
    private readonly Document _individualB;
    private readonly Document _generalA;

    public DocumentAccessUseCasesTests()
    {
        _letterheads.Images[(_letterheadId, LetterheadImageKind.Header)] = new LetterheadImageDto(TestImages.Png, "image/png");

        _individualA = AddDocument(DocumentType.AcademicLoadIndividual, new DocumentScope(ProgramA, Period, TeacherA));
        _individualB = AddDocument(DocumentType.AcademicLoadIndividual, new DocumentScope(ProgramB, Period, TeacherB));
        _generalA = AddDocument(DocumentType.AcademicLoadGeneral, new DocumentScope(ProgramA, Period, null));
    }

    [Fact]
    public async Task GetDocuments_AsTeacher_ShouldReturnOnlyOwnIndividualDocument()
    {
        var teacher = Viewer(isTeacher: true, teacherIds: [TeacherA], programIds: []);

        var result = await new GetDocumentsUseCase(_documents).ExecuteAsync(teacher, null, false, CancellationToken.None);

        var document = Assert.Single(result);
        Assert.Equal(_individualA.Id, document.DocumentId);
        Assert.Equal("AcademicLoadIndividual", document.DocumentType);
        Assert.Equal(TeacherA, document.TeacherId);
    }

    [Fact]
    public async Task GetDocuments_AsDivisionHead_ShouldReturnIndividualAndGeneralOfOwnPrograms()
    {
        var divisionHead = Viewer(isDivisionHead: true, teacherIds: [], programIds: [ProgramA]);

        var result = await new GetDocumentsUseCase(_documents).ExecuteAsync(divisionHead, null, false, CancellationToken.None);

        Assert.Equal(
            new[] { _individualA.Id, _generalA.Id }.OrderBy(id => id),
            result.Select(document => document.DocumentId).OrderBy(id => id));
    }

    [Fact]
    public async Task GetDocuments_WhenPersonIsTeacherButTokenHasNoTeacherRole_ShouldReturnNothing()
    {
        // La persona es docente según las copias locales, pero el token solo trae el rol de Jefe de División
        // y no tiene programas asociados.
        var viewer = Viewer(isDivisionHead: true, teacherIds: [TeacherA], programIds: []);

        var result = await new GetDocumentsUseCase(_documents).ExecuteAsync(viewer, null, false, CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetDocuments_WithoutLinkedAccount_ShouldReturnNothing()
    {
        var viewer = new DocumentViewer(Guid.NewGuid(), IsTeacher: true, IsDivisionHead: true);

        var result = await new GetDocumentsUseCase(_documents).ExecuteAsync(viewer, null, false, CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetDocuments_ShouldExcludeSupersededUnlessRequested()
    {
        var replaced = _individualA.CreateNextVersion(new DocumentContent(_serializer.Serialize(SampleDocumentData.Individual()), 1, _letterheadId), Guid.NewGuid(), Now.AddDays(1));
        _documents.Documents.Add(replaced);
        var teacher = Viewer(isTeacher: true, teacherIds: [TeacherA], programIds: []);
        var useCase = new GetDocumentsUseCase(_documents);

        var current = await useCase.ExecuteAsync(teacher, null, false, CancellationToken.None);
        var withHistory = await useCase.ExecuteAsync(teacher, null, true, CancellationToken.None);

        Assert.Equal(replaced.Id, Assert.Single(current).DocumentId);
        Assert.Equal(2, withHistory.Count);
        Assert.Contains(withHistory, document => document.Status == "Superseded" && document.DocumentId == _individualA.Id);
    }

    [Fact]
    public async Task GetDocuments_WithPeriodFilter_ShouldReturnOnlyThatPeriod()
    {
        var divisionHead = Viewer(isDivisionHead: true, teacherIds: [], programIds: [ProgramA]);

        var result = await new GetDocumentsUseCase(_documents).ExecuteAsync(divisionHead, Guid.NewGuid(), false, CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task Download_OwnIndividualDocument_ShouldRenderPdf()
    {
        var teacher = Viewer(isTeacher: true, teacherIds: [TeacherA], programIds: []);

        var rendered = await CreateDownloadUseCase().ExecuteAsync(teacher, _individualA.Id, CancellationToken.None);

        Assert.Equal("oficio-carga-academica-individual-v1.pdf", rendered.FileName);
        Assert.NotEmpty(rendered.Content);
    }

    [Fact]
    public async Task Download_DocumentOfAnotherTeacher_ShouldThrowNotFoundAndNotRender()
    {
        var teacher = Viewer(isTeacher: true, teacherIds: [TeacherA], programIds: []);

        await Assert.ThrowsAsync<DocumentNotFoundException>(() =>
            CreateDownloadUseCase().ExecuteAsync(teacher, _individualB.Id, CancellationToken.None));
        Assert.Null(_renderer.RenderedTemplateVersion);
    }

    [Fact]
    public async Task Download_GeneralDocumentAsTeacher_ShouldThrowNotFound()
    {
        var teacher = Viewer(isTeacher: true, teacherIds: [TeacherA], programIds: []);

        await Assert.ThrowsAsync<DocumentNotFoundException>(() =>
            CreateDownloadUseCase().ExecuteAsync(teacher, _generalA.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Download_GeneralDocumentAsDivisionHeadOfProgram_ShouldRenderPdf()
    {
        var divisionHead = Viewer(isDivisionHead: true, teacherIds: [], programIds: [ProgramA]);

        var rendered = await CreateDownloadUseCase().ExecuteAsync(divisionHead, _generalA.Id, CancellationToken.None);

        Assert.Equal("oficio-carga-academica-general-v1.pdf", rendered.FileName);
    }

    [Fact]
    public async Task Download_DocumentOfAnotherProgramAsDivisionHead_ShouldThrowNotFound()
    {
        var divisionHead = Viewer(isDivisionHead: true, teacherIds: [], programIds: [ProgramA]);

        await Assert.ThrowsAsync<DocumentNotFoundException>(() =>
            CreateDownloadUseCase().ExecuteAsync(divisionHead, _individualB.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Download_WhenDocumentDoesNotExist_ShouldThrowNotFound()
    {
        var divisionHead = Viewer(isDivisionHead: true, teacherIds: [], programIds: [ProgramA]);

        await Assert.ThrowsAsync<DocumentNotFoundException>(() =>
            CreateDownloadUseCase().ExecuteAsync(divisionHead, Guid.NewGuid(), CancellationToken.None));
    }

    private DownloadDocumentUseCase CreateDownloadUseCase()
    {
        return new DownloadDocumentUseCase(_documents, new RenderDocumentUseCase(_documents, _letterheads, _serializer, _renderer));
    }

    private DocumentViewer Viewer(Guid[] teacherIds, Guid[] programIds, bool isTeacher = false, bool isDivisionHead = false)
    {
        var userId = Guid.NewGuid();
        _documents.AccessScopes[userId] = new DocumentAccessScope(teacherIds, programIds);

        return new DocumentViewer(userId, isTeacher, isDivisionHead);
    }

    private Document AddDocument(DocumentType documentType, DocumentScope scope)
    {
        var data = documentType == DocumentType.AcademicLoadIndividual ? SampleDocumentData.Individual() : SampleDocumentData.General();
        var document = Document.CreateFirstVersion(
            TenantId,
            documentType,
            "AcademicLoad",
            Guid.NewGuid(),
            scope,
            new DocumentContent(_serializer.Serialize(data), 1, _letterheadId),
            Guid.NewGuid(),
            Now);

        _documents.Documents.Add(document);

        return document;
    }
}
