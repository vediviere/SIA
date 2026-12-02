using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SIA.IdentityService.Application.Common.Exceptions;
using SIA.IdentityService.Application.Interfaces.DataStores;
using SIA.IdentityService.Domain.Entities;
using SIA.IdentityService.Domain.Enums;
using SIA.IdentityService.Infrastructure.Persistence.Entities;
using SIA.IdentityService.Infrastructure.Persistence.Contexts;

namespace SIA.IdentityService.Infrastructure.Persistence.DataStores;

public sealed class RefreshTokenDataStore : IRefreshTokenDataStore
{
  private readonly IdentityDbContext _dbContext;

  public RefreshTokenDataStore(IdentityDbContext dbContext)
  {
    _dbContext = dbContext;
  }

  public async Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken)
  {
    await _dbContext.RefreshTokens.AddAsync(refreshToken, cancellationToken);
    await _dbContext.SaveChangesAsync(cancellationToken);
  }

  public Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken)
  {
    return _dbContext.RefreshTokens.FirstOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);
  }

  public async Task RotateAsync(RefreshToken currentToken, RefreshToken newToken, CancellationToken cancellationToken)
  {
    await _dbContext.RefreshTokens.AddAsync(newToken, cancellationToken);

    try
    {
      await _dbContext.SaveChangesAsync(cancellationToken);
    }
    catch (DbUpdateConcurrencyException)
    {
      // Otra solicitud rotó el mismo token primero: este uso ya no es válido.
      throw new RefreshTokenException();
    }
  }

  public Task RevokeAsync(RefreshToken refreshToken, CancellationToken cancellationToken)
  {
    return _dbContext.SaveChangesAsync(cancellationToken);
  }

  public async Task<int> RevokeFamilyAfterReuseAsync(RefreshToken reusedToken, Guid tenantId, Guid correlationId, CancellationToken cancellationToken)
  {
    var utcNow = DateTime.UtcNow;

    var activeFamilyTokens = await _dbContext.RefreshTokens
      .Where(token => token.FamilyId == reusedToken.FamilyId && token.RevokedAtUtc == null && token.ExpiresAtUtc > utcNow)
      .ToListAsync(cancellationToken);

    foreach (var token in activeFamilyTokens)
    {
      token.Revoke(RefreshTokenRevocationReason.ReuseDetected);
    }

    var auditLog = new AuditLog(
      tenantId,
      "RefreshTokenReuseDetected",
      "RefreshToken",
      reusedToken.Id.ToString(),
      correlationId,
      reusedToken.UserId,
      newValues: JsonSerializer.Serialize(new
      {
        reusedToken.FamilyId,
        RevokedTokenIds = activeFamilyTokens.Select(token => token.Id).ToArray()
      }));

    await _dbContext.AuditLogs.AddAsync(auditLog, cancellationToken);
    await _dbContext.SaveChangesAsync(cancellationToken);

    return activeFamilyTokens.Count;
  }
}
