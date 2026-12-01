using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SIA.IdentityService.Application.Common.Exceptions;
using SIA.IdentityService.Domain.Entities;
using SIA.IdentityService.Domain.Enums;
using SIA.IdentityService.Infrastructure.Persistence.Contexts;
using SIA.IdentityService.Infrastructure.Persistence.DataStores;

namespace SIA.IdentityService.Tests.Infrastructure.Persistence;

public sealed class RefreshTokenDataStoreTests
{
    [Fact]
    public async Task RevokeFamilyAfterReuseAsync_ShouldRevokeOnlyActiveTokensOfTheFamilyAndAudit()
    {
        var userId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();
        await using var dbContext = CreateContext();

        var first = new RefreshToken(userId, "hash-1", DateTime.UtcNow.AddDays(7));
        var second = first.Rotate("hash-2", DateTime.UtcNow.AddDays(7));
        var otherSession = new RefreshToken(userId, "hash-other", DateTime.UtcNow.AddDays(7));
        dbContext.RefreshTokens.AddRange(first, second, otherSession);
        await dbContext.SaveChangesAsync();

        var revoked = await new RefreshTokenDataStore(dbContext)
            .RevokeFamilyAfterReuseAsync(first, tenantId, correlationId, CancellationToken.None);

        Assert.Equal(1, revoked);
        Assert.Equal(RefreshTokenRevocationReason.ReuseDetected, second.RevocationReason);
        Assert.Equal(RefreshTokenRevocationReason.Rotated, first.RevocationReason);
        Assert.True(otherSession.IsActive(DateTime.UtcNow));

        var audit = Assert.Single(dbContext.AuditLogs);
        Assert.Equal("RefreshTokenReuseDetected", audit.Action);
        Assert.Equal(first.Id.ToString(), audit.EntityId);
        Assert.Equal(tenantId, audit.TenantId);
        Assert.Equal(userId, audit.UserId);
        Assert.Equal(correlationId, audit.CorrelationId);
        Assert.DoesNotContain("hash-", audit.NewValues);

        using var values = JsonDocument.Parse(audit.NewValues!);
        Assert.Equal(first.FamilyId, values.RootElement.GetProperty("FamilyId").GetGuid());
        Assert.Equal(second.Id, Assert.Single(values.RootElement.GetProperty("RevokedTokenIds").EnumerateArray()).GetGuid());
    }

    [Fact]
    public async Task RotateAsync_WhenTheSameTokenIsRotatedConcurrently_ShouldRejectTheSecondRotation()
    {
        var databaseName = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid();
        var original = new RefreshToken(userId, "hash-original", DateTime.UtcNow.AddDays(7));

        await using (var seedContext = CreateContext(databaseName))
        {
            seedContext.RefreshTokens.Add(original);
            await seedContext.SaveChangesAsync();
        }

        await using var firstContext = CreateContext(databaseName);
        await using var secondContext = CreateContext(databaseName);
        var firstStore = new RefreshTokenDataStore(firstContext);
        var secondStore = new RefreshTokenDataStore(secondContext);
        var firstCopy = (await firstStore.GetByHashAsync("hash-original", CancellationToken.None))!;
        var secondCopy = (await secondStore.GetByHashAsync("hash-original", CancellationToken.None))!;

        await firstStore.RotateAsync(firstCopy, firstCopy.Rotate("hash-a", DateTime.UtcNow.AddDays(7)), CancellationToken.None);

        await Assert.ThrowsAsync<RefreshTokenException>(() =>
            secondStore.RotateAsync(secondCopy, secondCopy.Rotate("hash-b", DateTime.UtcNow.AddDays(7)), CancellationToken.None));

        await using var verificationContext = CreateContext(databaseName);
        var stored = await verificationContext.RefreshTokens.AsNoTracking().SingleAsync(token => token.TokenHash == "hash-original");
        var firstReplacement = await verificationContext.RefreshTokens.AsNoTracking().SingleAsync(token => token.TokenHash == "hash-a");
        Assert.Equal(firstReplacement.Id, stored.ReplacedByTokenId);

        // InMemory no es transaccional y conserva el insert de "hash-b"; en SQL Server SaveChangesAsync
        // revierte el insert junto con la actualización rechazada.
    }

    private static IdentityDbContext CreateContext(string? databaseName = null)
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString())
            .Options;

        return new IdentityDbContext(options);
    }
}
