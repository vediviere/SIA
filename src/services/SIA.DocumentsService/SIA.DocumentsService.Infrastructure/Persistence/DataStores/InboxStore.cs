using Microsoft.EntityFrameworkCore;
using SIA.BuildingBlocks.Messaging.Inbox;
using SIA.DocumentsService.Infrastructure.Persistence.Contexts;

namespace SIA.DocumentsService.Infrastructure.Persistence.DataStores;

public sealed class InboxStore : IInboxStore
{
    private readonly DocumentsDbContext _dbContext;

    public InboxStore(DocumentsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<InboxMessage?> GetAsync(Guid messageId, string consumerName, CancellationToken cancellationToken)
    {
        return _dbContext.InboxMessages.FirstOrDefaultAsync(
            message => message.MessageId == messageId && message.ConsumerName == consumerName,
            cancellationToken);
    }

    public async Task AddAsync(InboxMessage message, CancellationToken cancellationToken)
    {
        await _dbContext.InboxMessages.AddAsync(message, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
