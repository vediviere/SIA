using System.Text.Json;
using Microsoft.EntityFrameworkCore;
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

    private static IdentityDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new IdentityDbContext(options);
    }
}
