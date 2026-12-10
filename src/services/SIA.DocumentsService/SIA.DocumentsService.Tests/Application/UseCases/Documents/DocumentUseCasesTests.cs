using SIA.DocumentsService.Application.Common.Exceptions;
using SIA.DocumentsService.Application.DTOs.Documents;
using SIA.DocumentsService.Application.DTOs.Letterheads;
using SIA.DocumentsService.Application.UseCases.Documents;
using SIA.DocumentsService.Contracts.Responses.Letterheads;
using SIA.DocumentsService.Domain.Documents;
using SIA.DocumentsService.Domain.Enums;
using SIA.DocumentsService.Infrastructure.Documents;
using SIA.DocumentsService.Tests.Common;
using SIA.DocumentsService.Tests.Common.Fakes;

namespace SIA.DocumentsService.Tests.Application.UseCases.Documents;

public sealed class DocumentUseCasesTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid SourceId = Guid.NewGuid();
    private static readonly FixedTimeProvider Clock = new(new DateTimeOffset(2026, 8, 5, 15, 0, 0, TimeSpan.Zero));

    private readonly FakeDocumentDataStore _documents = new();
    private readonly FakeLetterheadQueries _letterheads = new();
    private readonly FakeDocumentRenderer _renderer = new();
    private readonly DocumentDataJsonSerializer _serializer = new();

    [Fact]
    public async Task Register_WithValidData_ShouldCreateFirstVersionWithSnapshotTemplateAndLetterhead()
    {
        var letterheadId = AddLetterhead(new DateOnly(2026, 8, 1));
        var correlationId = Guid.NewGuid();

        var result = await CreateRegisterUseCase().ExecuteAsync(Command(SampleDocumentData.Individual(), correlationId), CancellationToken.None);

        var document = Assert.Single(_documents.Documents);
        Assert.True(result.IsNewVersion);
        Assert.Equal(1, result.Version);
        Assert.Equal(TenantId, document.TenantId);
        Assert.Equal(DocumentType.AcademicLoadIndividual, document.DocumentType);
        Assert.Equal(SourceId, document.SourceId);
        Assert.Equal(correlationId, document.CorrelationId);
        Assert.Equal(letterheadId, document.LetterheadId);
        Assert.Equal(1, document.TemplateVersion);
        Assert.Equal(Clock.GetUtcNow().UtcDateTime, document.CreatedAtUtc);
        Assert.Equal(SampleDocumentData.Individual().Teacher, _serializer.Deserialize(document.DataSnapshot).Teacher);
    }

    [Fact]
    public async Task Register_ShouldUseLetterheadValidOnIssueDate()
    {
        var previous = AddLetterhead(new DateOnly(2026, 1, 10));
        AddLetterhead(new DateOnly(2026, 9, 1)); // posterior a la emisión (5 de agosto)

        await CreateRegisterUseCase().ExecuteAsync(Command(SampleDocumentData.Individual()), CancellationToken.None);

        Assert.Equal(previous, Assert.Single(_documents.Documents).LetterheadId);
    }

    [Fact]
    public async Task Register_WithoutLetterhead_ShouldNotCreateDocument()
    {
        await Assert.ThrowsAsync<LetterheadNotAvailableException>(() =>
            CreateRegisterUseCase().ExecuteAsync(Command(SampleDocumentData.Individual()), CancellationToken.None));

        Assert.Empty(_documents.Documents);
        Assert.Equal(0, _documents.SaveChangesCount);
    }

    [Fact]
    public async Task Register_SameDataTwice_ShouldNotCreateAnotherVersion()
    {
        AddLetterhead(new DateOnly(2026, 8, 1));
        var useCase = CreateRegisterUseCase();
        var first = await useCase.ExecuteAsync(Command(SampleDocumentData.Individual()), CancellationToken.None);

        var second = await useCase.ExecuteAsync(Command(SampleDocumentData.Individual()), CancellationToken.None);

        Assert.False(second.IsNewVersion);
        Assert.Equal(first.DocumentId, second.DocumentId);
        Assert.Single(_documents.Documents);
    }

    [Fact]
    public async Task Register_WithChangedData_ShouldCreateNextVersionAndKeepPrevious()
    {
        AddLetterhead(new DateOnly(2026, 8, 1));
        var useCase = CreateRegisterUseCase();
        await useCase.ExecuteAsync(Command(SampleDocumentData.Individual()), CancellationToken.None);
        var changed = SampleDocumentData.Individual() with { IssuedOn = new DateOnly(2026, 8, 20) };

        var result = await useCase.ExecuteAsync(Command(changed), CancellationToken.None);

        Assert.True(result.IsNewVersion);
        Assert.Equal(2, result.Version);
        Assert.Equal(2, _documents.Documents.Count);
        Assert.Equal(DocumentStatus.Superseded, _documents.Documents[0].Status);
        Assert.Equal(DocumentStatus.Current, _documents.Documents[1].Status);
        Assert.NotEqual(_documents.Documents[0].DataSnapshot, _documents.Documents[1].DataSnapshot);
    }

    [Fact]
    public async Task Render_ShouldUseStoredTemplateVersionAndLetterhead()
    {
        var letterheadId = AddLetterhead(new DateOnly(2026, 8, 1));
        _letterheads.Images[(letterheadId, LetterheadImageKind.Header)] = new LetterheadImageDto(TestImages.Png, "image/png");
        var registered = await CreateRegisterUseCase().ExecuteAsync(Command(SampleDocumentData.General()), CancellationToken.None);

        // Aunque la plantilla actual cambie, la versión emitida se regenera con la suya.
        _renderer.CurrentTemplateVersion = 2;
        var rendered = await new RenderDocumentUseCase(_documents, _letterheads, _serializer, _renderer)
            .ExecuteAsync(registered.DocumentId, CancellationToken.None);

        Assert.Equal(1, _renderer.RenderedTemplateVersion);
        Assert.Equal(TestImages.Png, _renderer.RenderedLetterhead!.HeaderImage);
        Assert.Null(_renderer.RenderedLetterhead.FooterImage);
        Assert.Equal("oficio-carga-academica-general-v1.pdf", rendered.FileName);
    }

    [Fact]
    public async Task Render_WhenDocumentDoesNotExist_ShouldThrowNotFound()
    {
        var useCase = new RenderDocumentUseCase(_documents, _letterheads, _serializer, _renderer);

        await Assert.ThrowsAsync<DocumentNotFoundException>(() => useCase.ExecuteAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task Render_WhenLetterheadIsMissing_ShouldNotUseAnotherOne()
    {
        AddLetterhead(new DateOnly(2026, 8, 1));
        var registered = await CreateRegisterUseCase().ExecuteAsync(Command(SampleDocumentData.Individual()), CancellationToken.None);
        var useCase = new RenderDocumentUseCase(_documents, _letterheads, _serializer, _renderer);

        await Assert.ThrowsAsync<DocumentLetterheadMissingException>(() => useCase.ExecuteAsync(registered.DocumentId, CancellationToken.None));
    }

    private RegisterAcademicLoadDocumentUseCase CreateRegisterUseCase()
    {
        return new RegisterAcademicLoadDocumentUseCase(_documents, _letterheads, _serializer, _renderer, Clock);
    }

    private Guid AddLetterhead(DateOnly validFrom)
    {
        var id = Guid.NewGuid();
        _letterheads.Letterheads.Add(new LetterheadResponse(id, validFrom, "Instituto", "CDMX", "image/png", false, Guid.NewGuid(), DateTime.UtcNow));
        return id;
    }

    private static RegisterAcademicLoadDocumentCommand Command(AcademicLoadDocumentData data, Guid? correlationId = null)
    {
        return new RegisterAcademicLoadDocumentCommand(TenantId, "AcademicLoad", SourceId, SampleDocumentData.ScopeFor(data.DocumentType), data, correlationId ?? Guid.NewGuid());
    }
}
