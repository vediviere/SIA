using Microsoft.EntityFrameworkCore;
using SIA.DocumentsService.Application.DTOs.Documents;
using SIA.DocumentsService.Application.Interfaces.Queries;
using SIA.DocumentsService.Infrastructure.Persistence.Contexts;

namespace SIA.DocumentsService.Infrastructure.Persistence.Queries;

/// <summary>
/// Consultas de solo lectura; el filtro global limita todo al tenant actual (ADR-03).
/// </summary>
public sealed class DocumentQueries : IDocumentQueries
{
    private readonly DocumentsDbContext _dbContext;

    public DocumentQueries(DocumentsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<DocumentContentDto?> GetContentAsync(Guid documentId, CancellationToken cancellationToken)
    {
        return _dbContext.Documents
            .AsNoTracking()
            .Where(document => document.Id == documentId)
            .Select(document => new DocumentContentDto(
                document.Id,
                document.DocumentType,
                document.Version,
                document.DataSnapshot,
                document.TemplateVersion,
                document.LetterheadId))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
