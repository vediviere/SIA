using SIA.IdentityService.Domain.Enums;

namespace SIA.IdentityService.Domain.Entities;

public sealed class RefreshToken
{
  private RefreshToken() { }

  /// <summary>
  /// Crea un refresh token. Sin <paramref name="familyId"/> inicia una familia (sesión) nueva;
  /// los tokens rotados heredan la familia del token que reemplazan.
  /// </summary>
  public RefreshToken(Guid userId, string tokenHash, DateTime expiresAtUtc, Guid? familyId = null)
  {
    if (userId == Guid.Empty)
    {
      throw new ArgumentException("El usuario es obligatorio.", nameof(userId));
    }

    if (string.IsNullOrWhiteSpace(tokenHash))
    {
      throw new ArgumentException("El hash del token es obligatorio.", nameof(tokenHash));
    }

    if (familyId == Guid.Empty)
    {
      throw new ArgumentException("La familia del token no es válida.", nameof(familyId));
    }

    Id = Guid.NewGuid();
    UserId = userId;
    TokenHash = tokenHash;
    FamilyId = familyId ?? Id;
    CreatedAtUtc = DateTime.UtcNow;
    ExpiresAtUtc = expiresAtUtc;
  }

  public Guid Id { get; private set; }
  public Guid UserId { get; private set; }
  public string TokenHash { get; private set; } = string.Empty;
  public Guid FamilyId { get; private set; }
  public Guid? ReplacedByTokenId { get; private set; }
  public DateTime CreatedAtUtc { get; private set; }
  public DateTime ExpiresAtUtc { get; private set; }
  public DateTime? RevokedAtUtc { get; private set; }
  public RefreshTokenRevocationReason? RevocationReason { get; private set; }

  public bool IsActive(DateTime utcNow) => RevokedAtUtc is null && ExpiresAtUtc > utcNow;

  /// <summary>
  /// El token ya se usó para obtener otro: volver a presentarlo es una reutilización.
  /// </summary>
  public bool WasRotated => RevocationReason == RefreshTokenRevocationReason.Rotated;

  public RefreshToken Rotate(string newTokenHash, DateTime newExpiresAtUtc)
  {
    if (RevokedAtUtc is not null)
    {
      throw new InvalidOperationException("No se puede rotar un refresh token revocado.");
    }

    var replacement = new RefreshToken(UserId, newTokenHash, newExpiresAtUtc, FamilyId);

    RevokedAtUtc = DateTime.UtcNow;
    RevocationReason = RefreshTokenRevocationReason.Rotated;
    ReplacedByTokenId = replacement.Id;

    return replacement;
  }

  public void Revoke() => Revoke(RefreshTokenRevocationReason.Logout);

  public void Revoke(RefreshTokenRevocationReason reason)
  {
    if (reason == RefreshTokenRevocationReason.Rotated)
    {
      throw new ArgumentException("La rotación se registra con Rotate.", nameof(reason));
    }

    if (RevokedAtUtc is null)
    {
      RevokedAtUtc = DateTime.UtcNow;
      RevocationReason = reason;
    }
  }
}
