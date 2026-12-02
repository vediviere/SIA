using SIA.IdentityService.Domain.Entities;
using SIA.IdentityService.Domain.Enums;

namespace SIA.IdentityService.Tests.Domain;

public sealed class RefreshTokenTests
{
  [Fact]
  public void Constructor_WithValidData_ShouldCreateActiveToken()
  {
    var token = new RefreshToken(Guid.NewGuid(), "token-hash", DateTime.UtcNow.AddDays(7));

    Assert.NotEqual(Guid.Empty, token.Id);
    Assert.True(token.IsActive(DateTime.UtcNow));
    Assert.Null(token.RevokedAtUtc);
  }

  [Fact]
  public void Revoke_ShouldDeactivateToken()
  {
    var token = new RefreshToken(Guid.NewGuid(), "token-hash", DateTime.UtcNow.AddDays(7));

    token.Revoke();

    Assert.NotNull(token.RevokedAtUtc);
    Assert.False(token.IsActive(DateTime.UtcNow));
    Assert.Equal(RefreshTokenRevocationReason.Logout, token.RevocationReason);
    Assert.False(token.WasRotated);
  }

  [Fact]
  public void Constructor_WithoutFamily_ShouldStartNewFamily()
  {
    var token = new RefreshToken(Guid.NewGuid(), "token-hash", DateTime.UtcNow.AddDays(7));

    Assert.Equal(token.Id, token.FamilyId);
  }

  [Fact]
  public void Rotate_ShouldLinkReplacementInSameFamilyAndMarkTokenAsRotated()
  {
    var token = new RefreshToken(Guid.NewGuid(), "token-hash", DateTime.UtcNow.AddDays(7));

    var replacement = token.Rotate("new-hash", DateTime.UtcNow.AddDays(7));

    Assert.Equal(token.FamilyId, replacement.FamilyId);
    Assert.Equal(token.UserId, replacement.UserId);
    Assert.Equal(replacement.Id, token.ReplacedByTokenId);
    Assert.True(token.WasRotated);
    Assert.False(token.IsActive(DateTime.UtcNow));
    Assert.True(replacement.IsActive(DateTime.UtcNow));
  }

  [Fact]
  public void Rotate_WhenTokenIsRevoked_ShouldThrow()
  {
    var token = new RefreshToken(Guid.NewGuid(), "token-hash", DateTime.UtcNow.AddDays(7));
    token.Rotate("new-hash", DateTime.UtcNow.AddDays(7));

    Assert.Throws<InvalidOperationException>(() => token.Rotate("other-hash", DateTime.UtcNow.AddDays(7)));
  }

  [Fact]
  public void Revoke_WithRotatedReason_ShouldThrow()
  {
    var token = new RefreshToken(Guid.NewGuid(), "token-hash", DateTime.UtcNow.AddDays(7));

    Assert.Throws<ArgumentException>(() => token.Revoke(RefreshTokenRevocationReason.Rotated));
  }

  [Fact]
  public void Revoke_WhenAlreadyRevoked_ShouldKeepOriginalReason()
  {
    var token = new RefreshToken(Guid.NewGuid(), "token-hash", DateTime.UtcNow.AddDays(7));
    token.Revoke(RefreshTokenRevocationReason.AccountChanged);

    token.Revoke(RefreshTokenRevocationReason.ReuseDetected);

    Assert.Equal(RefreshTokenRevocationReason.AccountChanged, token.RevocationReason);
  }
}
