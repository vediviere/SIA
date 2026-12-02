using Microsoft.EntityFrameworkCore;
using SIA.DocumentsService.Application.Interfaces.DataStores;
using SIA.DocumentsService.Domain.References;
using SIA.DocumentsService.Infrastructure.Persistence.Contexts;

namespace SIA.DocumentsService.Infrastructure.Persistence.DataStores;

public sealed class ReferenceDataStore : IReferenceDataStore
{
    private readonly DocumentsDbContext _dbContext;

    public ReferenceDataStore(DocumentsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<TReference?> FindAsync<TReference>(Guid id, CancellationToken cancellationToken)
        where TReference : ReferenceData
    {
        // El filtro global limita la búsqueda al tenant actual (ADR-03).
        return _dbContext.Set<TReference>().FirstOrDefaultAsync(reference => reference.Id == id, cancellationToken);
    }

    public async Task AddAsync<TReference>(TReference reference, CancellationToken cancellationToken)
        where TReference : ReferenceData
    {
        await _dbContext.Set<TReference>().AddAsync(reference, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // El contexto lo comparte el filtro de Inbox, que guarda el fallo después. Si el cambio pendiente
            // siguiera rastreado, ese segundo guardado fallaría igual y ocultaría el error original.
            foreach (var entry in _dbContext.ChangeTracker.Entries<ReferenceData>().ToList())
            {
                entry.State = EntityState.Detached;
            }

            throw;
        }
    }
}
