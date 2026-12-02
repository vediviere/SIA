using Microsoft.EntityFrameworkCore;
using SIA.DocumentsService.Application.Interfaces.DataStores;
using SIA.DocumentsService.Domain.Entities;
using SIA.DocumentsService.Domain.Enums;
using SIA.DocumentsService.Infrastructure.Persistence.Contexts;

namespace SIA.DocumentsService.Infrastructure.Persistence.DataStores;

public sealed class DocumentDataStore : IDocumentDataStore
{
    private readonly DocumentsDbContext _dbContext;

    public DocumentDataStore(DocumentsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Document?> GetCurrentAsync(DocumentType documentType, string sourceType, Guid sourceId, CancellationToken cancellationToken)
    {
        var normalizedSourceType = sourceType.Trim();

        // Con seguimiento: la versión vigente se marca como histórica al crear la siguiente.
        return _dbContext.Documents.FirstOrDefaultAsync(
            document => document.DocumentType == documentType
                && document.SourceType == normalizedSourceType
                && document.SourceId == sourceId
                && document.Status == DocumentStatus.Current,
            cancellationToken);
    }

    public async Task AddAsync(Document document, CancellationToken cancellationToken)
    {
        await _dbContext.Documents.AddAsync(document, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        // El índice único (tenant, tipo, origen, versión) impide duplicar una versión si dos eventos llegan a la vez.
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
