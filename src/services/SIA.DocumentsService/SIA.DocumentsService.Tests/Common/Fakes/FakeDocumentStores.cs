using SIA.DocumentsService.Application.DTOs.Documents;
using SIA.DocumentsService.Application.Interfaces.DataStores;
using SIA.DocumentsService.Application.Interfaces.Documents;
using SIA.DocumentsService.Application.Interfaces.Queries;
using SIA.DocumentsService.Domain.Documents;
using SIA.DocumentsService.Domain.Entities;
using SIA.DocumentsService.Domain.Enums;

namespace SIA.DocumentsService.Tests.Common.Fakes;

public sealed class FakeDocumentDataStore : IDocumentDataStore, IDocumentQueries
{
    public List<Document> Documents { get; } = [];

    public int SaveChangesCount { get; private set; }

    public Task<Document?> GetCurrentAsync(DocumentType documentType, string sourceType, Guid sourceId, CancellationToken cancellationToken)
    {
        return Task.FromResult(Documents.SingleOrDefault(document =>
            document.DocumentType == documentType
            && document.SourceType == sourceType.Trim()
            && document.SourceId == sourceId
            && document.Status == DocumentStatus.Current));
    }

    public Task AddAsync(Document document, CancellationToken cancellationToken)
    {
        Documents.Add(document);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveChangesCount++;
        return Task.CompletedTask;
    }

    public Task<DocumentContentDto?> GetContentAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var document = Documents.SingleOrDefault(item => item.Id == documentId);

        return Task.FromResult(document is null
            ? null
            : new DocumentContentDto(document.Id, document.DocumentType, document.Version, document.DataSnapshot, document.TemplateVersion, document.LetterheadId));
    }
}

/// <summary>
/// Generador falso: registra la llamada y devuelve unos bytes fijos.
/// </summary>
public sealed class FakeDocumentRenderer : IAcademicLoadDocumentRenderer
{
    public int CurrentTemplateVersion { get; set; } = 1;

    public int? RenderedTemplateVersion { get; private set; }

    public DocumentLetterhead? RenderedLetterhead { get; private set; }

    public byte[] Render(AcademicLoadDocumentData data, DocumentLetterhead letterhead, int templateVersion)
    {
        RenderedTemplateVersion = templateVersion;
        RenderedLetterhead = letterhead;
        return "%PDF-fake"u8.ToArray();
    }
}
