using SIA.IdentityService.Application.Interfaces.DataStores;
using SIA.IdentityService.Domain.Entities;
using SIA.IdentityService.Domain.Enums;

namespace SIA.IdentityService.Tests.Common.Fakes;

/// <summary>
/// Guarda los tokens en memoria y respeta la familia de cada uno, para probar rotación y reutilización.
/// </summary>
public sealed class FakeRefreshTokenDataStore : IRefreshTokenDataStore
{
    public List<RefreshToken> Tokens { get; } = [];

    public int RotateCallCount { get; private set; }
    public int ReuseRevocationCallCount { get; private set; }
    public Guid? LastReuseTenantId { get; private set; }
    public Guid? LastReuseCorrelationId { get; private set; }

    public FakeRefreshTokenDataStore(params RefreshToken[] tokens)
    {
        Tokens.AddRange(tokens);
    }

    public Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken)
    {
        Tokens.Add(refreshToken);
        return Task.CompletedTask;
    }

    public Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken)
        => Task.FromResult(Tokens.FirstOrDefault(token => token.TokenHash == tokenHash));

    public Task RotateAsync(RefreshToken currentToken, RefreshToken newToken, CancellationToken cancellationToken)
    {
        RotateCallCount++;
        Tokens.Add(newToken);
        return Task.CompletedTask;
    }

    public Task RevokeAsync(RefreshToken refreshToken, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<int> RevokeFamilyAfterReuseAsync(RefreshToken reusedToken, Guid tenantId, Guid correlationId, CancellationToken cancellationToken)
    {
        ReuseRevocationCallCount++;
        LastReuseTenantId = tenantId;
        LastReuseCorrelationId = correlationId;

        var active = Tokens
            .Where(token => token.FamilyId == reusedToken.FamilyId && token.IsActive(DateTime.UtcNow))
            .ToList();

        foreach (var token in active)
        {
            token.Revoke(RefreshTokenRevocationReason.ReuseDetected);
        }

        return Task.FromResult(active.Count);
    }
}
