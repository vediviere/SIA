using SIA.DocumentsService.Application.DTOs.Documents;
using SIA.DocumentsService.Application.Interfaces.DataStores;
using SIA.DocumentsService.Application.Interfaces.Documents;
using SIA.DocumentsService.Application.Interfaces.Queries;
using SIA.DocumentsService.Contracts.Responses.Documents;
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

    /// <summary>
    /// Alcance que devuelven las copias locales por cuenta; una cuenta sin entrada no tiene alcance.
    /// </summary>
    public Dictionary<Guid, DocumentAccessScope> AccessScopes { get; } = [];

    public Task<DocumentAccessDto?> GetAccessAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var document = Documents.SingleOrDefault(item => item.Id == documentId);

        return Task.FromResult(document is null
            ? null
            : new DocumentAccessDto(document.Id, document.DocumentType, document.EducationalProgramId, document.TeacherId));
    }

    public Task<DocumentAccessScope> GetAccessScopeAsync(Guid userId, CancellationToken cancellationToken)
    {
        return Task.FromResult(AccessScopes.GetValueOrDefault(userId, DocumentAccessScope.None));
    }

    public Task<IReadOnlyList<DocumentResponse>> ListAsync(
        DocumentAccessScope scope,
        Guid? academicPeriodId,
        bool includeSuperseded,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<DocumentResponse> result = Documents
            .Where(document => scope.CanView(document.DocumentType, document.EducationalProgramId, document.TeacherId))
            .Where(document => academicPeriodId is null || document.AcademicPeriodId == academicPeriodId)
            .Where(document => includeSuperseded || document.Status == DocumentStatus.Current)
            .OrderByDescending(document => document.CreatedAtUtc)
            .Select(document => new DocumentResponse(
                document.Id,
                document.DocumentType.ToString(),
                document.Version,
                document.Status.ToString(),
                document.EducationalProgramId,
                document.AcademicPeriodId,
                document.TeacherId,
                document.CreatedAtUtc,
                document.SupersededAtUtc))
            .ToList();

        return Task.FromResult(result);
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
