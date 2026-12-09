using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SIA.DocumentsService.Application.Common.Exceptions;
using SIA.DocumentsService.Application.Interfaces.DataStores;
using SIA.DocumentsService.Domain.Entities;
using SIA.DocumentsService.Infrastructure.Persistence.Contexts;

namespace SIA.DocumentsService.Infrastructure.Persistence.DataStores;

public sealed class LetterheadDataStore : ILetterheadDataStore
{
    // Violación de índice único en SQL Server.
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    private readonly DocumentsDbContext _dbContext;

    public LetterheadDataStore(DocumentsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> ExistsWithValidFromAsync(DateOnly validFrom, CancellationToken cancellationToken)
    {
        return _dbContext.Letterheads.AnyAsync(letterhead => letterhead.ValidFrom == validFrom, cancellationToken);
    }

    public async Task AddAsync(Letterhead letterhead, CancellationToken cancellationToken)
    {
        await _dbContext.Letterheads.AddAsync(letterhead, cancellationToken);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation })
        {
            // Dos solicitudes simultáneas con la misma fecha: la segunda llega aquí.
            _dbContext.Entry(letterhead).State = EntityState.Detached;
            throw new DuplicateLetterheadException(letterhead.ValidFrom);
        }
    }
}
