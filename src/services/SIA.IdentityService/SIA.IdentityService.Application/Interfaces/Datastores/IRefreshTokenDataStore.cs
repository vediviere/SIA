using SIA.IdentityService.Domain.Entities;

namespace SIA.IdentityService.Application.Interfaces.DataStores;

public interface IRefreshTokenDataStore
{
  Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken);
  Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken);
  Task RotateAsync(RefreshToken currentToken, RefreshToken newToken, CancellationToken cancellationToken);
  Task RevokeAsync(RefreshToken refreshToken, CancellationToken cancellationToken);

  /// <summary>
  /// Revoca todos los tokens activos de la familia del token reutilizado y registra el incidente
  /// en la auditoría (sin el token), en una sola transacción. Devuelve cuántos tokens se revocaron.
  /// </summary>
  Task<int> RevokeFamilyAfterReuseAsync(RefreshToken reusedToken, Guid tenantId, Guid correlationId, CancellationToken cancellationToken);
}
