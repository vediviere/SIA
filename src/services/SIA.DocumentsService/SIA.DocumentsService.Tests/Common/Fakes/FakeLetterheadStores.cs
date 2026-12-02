using SIA.DocumentsService.Application.DTOs.Letterheads;
using SIA.DocumentsService.Application.Interfaces.DataStores;
using SIA.DocumentsService.Application.Interfaces.Queries;
using SIA.DocumentsService.Contracts.Responses.Letterheads;
using SIA.DocumentsService.Domain.Entities;

namespace SIA.DocumentsService.Tests.Common.Fakes;

public sealed class FakeLetterheadDataStore : ILetterheadDataStore
{
    public List<Letterhead> Letterheads { get; } = [];

    public Task<bool> ExistsWithValidFromAsync(DateOnly validFrom, CancellationToken cancellationToken)
    {
        return Task.FromResult(Letterheads.Any(letterhead => letterhead.ValidFrom == validFrom));
    }

    public Task AddAsync(Letterhead letterhead, CancellationToken cancellationToken)
    {
        Letterheads.Add(letterhead);
        return Task.CompletedTask;
    }
}

public sealed class FakeLetterheadQueries : ILetterheadQueries
{
    public List<LetterheadResponse> Letterheads { get; } = [];

    public Dictionary<(Guid Id, LetterheadImageKind Kind), LetterheadImageDto> Images { get; } = [];

    public CurrentAcademicPeriodResponse? CurrentPeriod { get; set; }

    public Task<IReadOnlyList<LetterheadResponse>> ListAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyList<LetterheadResponse>>(Letterheads.OrderByDescending(letterhead => letterhead.ValidFrom).ToList());
    }

    public Task<LetterheadResponse?> GetEffectiveAsync(DateOnly date, CancellationToken cancellationToken)
    {
        return Task.FromResult(Letterheads
            .Where(letterhead => letterhead.ValidFrom <= date)
            .OrderByDescending(letterhead => letterhead.ValidFrom)
            .FirstOrDefault());
    }

    public Task<LetterheadImageDto?> GetImageAsync(Guid letterheadId, LetterheadImageKind kind, CancellationToken cancellationToken)
    {
        Images.TryGetValue((letterheadId, kind), out var image);
        return Task.FromResult(image);
    }

    public Task<CurrentAcademicPeriodResponse?> GetCurrentAcademicPeriodAsync(DateOnly date, CancellationToken cancellationToken)
    {
        return Task.FromResult(CurrentPeriod);
    }
}

public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
