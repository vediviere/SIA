using SIA.DocumentsService.Application.Interfaces.DataStores;
using SIA.DocumentsService.Domain.References;

namespace SIA.DocumentsService.Tests.Common.Fakes;

public sealed class FakeReferenceDataStore : IReferenceDataStore
{
    private readonly Dictionary<(Type Type, Guid Id), ReferenceData> _references = [];

    public int SaveChangesCount { get; private set; }

    public IReadOnlyCollection<ReferenceData> References => _references.Values;

    public void Seed(ReferenceData reference)
    {
        _references[(reference.GetType(), reference.Id)] = reference;
    }

    public Task<TReference?> FindAsync<TReference>(Guid id, CancellationToken cancellationToken)
        where TReference : ReferenceData
    {
        _references.TryGetValue((typeof(TReference), id), out var reference);

        return Task.FromResult(reference as TReference);
    }

    public Task AddAsync<TReference>(TReference reference, CancellationToken cancellationToken)
        where TReference : ReferenceData
    {
        _references[(typeof(TReference), reference.Id)] = reference;

        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveChangesCount++;

        return Task.CompletedTask;
    }
}
