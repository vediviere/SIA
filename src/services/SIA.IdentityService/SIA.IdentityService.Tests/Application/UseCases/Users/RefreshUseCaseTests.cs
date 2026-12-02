using SIA.IdentityService.Application.Common.Exceptions;
using SIA.IdentityService.Application.Interfaces.DataStores;
using SIA.IdentityService.Application.Interfaces.Security;
using SIA.IdentityService.Application.Models;
using SIA.IdentityService.Application.UseCases.Users;
using SIA.IdentityService.Contracts.Requests.Users;
using SIA.IdentityService.Domain.Entities;
using SIA.IdentityService.Domain.Enums;
using SIA.IdentityService.Tests.Common.Fakes;

namespace SIA.IdentityService.Tests.Application.UseCases.Users;

public sealed class RefreshUseCaseTests
{
  [Fact]
  public async Task ExecuteAsync_WithValidToken_ShouldRotateToken()
  {
    var user = new User(Guid.NewGuid(), "user@institucion.edu.mx", "hash");
    var currentToken = new RefreshToken(user.Id, "HASH:old-token", DateTime.UtcNow.AddDays(7));
    var dataStore = new FakeRefreshTokenDataStore(currentToken);

    var result = await CreateUseCase(user, dataStore).ExecuteAsync(
      new RefreshRequest { RefreshToken = "old-token" },
      Guid.NewGuid(),
      CancellationToken.None);

    Assert.Equal("new-refresh-token", result.RefreshToken);
    Assert.NotNull(currentToken.RevokedAtUtc);
    Assert.Equal(1, dataStore.RotateCallCount);
  }

  [Fact]
  public async Task ExecuteAsync_WhenTokenDoesNotExist_ShouldThrowUnauthorized()
  {
    var useCase = CreateUseCase(null, new FakeRefreshTokenDataStore());

    await Assert.ThrowsAsync<RefreshTokenException>(() => useCase.ExecuteAsync(
      new RefreshRequest { RefreshToken = "invalid" },
      Guid.NewGuid(),
      CancellationToken.None));
  }

  [Fact]
  public async Task ExecuteAsync_WhenTokenIsRevoked_ShouldThrowUnauthorized()
  {
    var user = new User(Guid.NewGuid(), "user@institucion.edu.mx", "hash");
    var token = new RefreshToken(user.Id, "HASH:old-token", DateTime.UtcNow.AddDays(7));
    token.Revoke();

    var useCase = CreateUseCase(user, new FakeRefreshTokenDataStore(token));

    await Assert.ThrowsAsync<RefreshTokenException>(() => useCase.ExecuteAsync(
      new RefreshRequest { RefreshToken = "old-token" },
      Guid.NewGuid(),
      CancellationToken.None));
  }

  [Fact]
  public async Task ExecuteAsync_WhenUserIsInactive_ShouldThrowUnauthorized()
  {
    var user = new User(Guid.NewGuid(), "user@institucion.edu.mx", "hash");
    user.Deactivate();

    var token = new RefreshToken(user.Id, "HASH:old-token", DateTime.UtcNow.AddDays(7));
    var useCase = CreateUseCase(user, new FakeRefreshTokenDataStore(token));

    await Assert.ThrowsAsync<RefreshTokenException>(() => useCase.ExecuteAsync(
      new RefreshRequest { RefreshToken = "old-token" },
      Guid.NewGuid(),
      CancellationToken.None));
  }

  [Fact]
  public async Task ExecuteAsync_WithRotatedToken_ShouldBeUsableOnlyOnceAndKeepFamily()
  {
    var user = new User(Guid.NewGuid(), "user@institucion.edu.mx", "hash");
    var currentToken = new RefreshToken(user.Id, "HASH:old-token", DateTime.UtcNow.AddDays(7));
    var dataStore = new FakeRefreshTokenDataStore(currentToken);

    await CreateUseCase(user, dataStore).ExecuteAsync(new RefreshRequest { RefreshToken = "old-token" }, Guid.NewGuid(), CancellationToken.None);

    var replacement = Assert.Single(dataStore.Tokens, token => token.TokenHash == "HASH:new-refresh-token");
    Assert.Equal(currentToken.FamilyId, replacement.FamilyId);
    Assert.Equal(replacement.Id, currentToken.ReplacedByTokenId);
    Assert.True(currentToken.WasRotated);
  }

  [Fact]
  public async Task ExecuteAsync_WhenRotatedTokenIsReused_ShouldRevokeFamilyAndThrowUnauthorized()
  {
    var user = new User(Guid.NewGuid(), "user@institucion.edu.mx", "hash");
    var currentToken = new RefreshToken(user.Id, "HASH:old-token", DateTime.UtcNow.AddDays(7));
    var dataStore = new FakeRefreshTokenDataStore(currentToken);
    var useCase = CreateUseCase(user, dataStore);
    var correlationId = Guid.NewGuid();

    await useCase.ExecuteAsync(new RefreshRequest { RefreshToken = "old-token" }, Guid.NewGuid(), CancellationToken.None);
    var replacement = dataStore.Tokens.Single(token => token.TokenHash == "HASH:new-refresh-token");

    await Assert.ThrowsAsync<RefreshTokenException>(() => useCase.ExecuteAsync(
      new RefreshRequest { RefreshToken = "old-token" },
      correlationId,
      CancellationToken.None));

    Assert.Equal(1, dataStore.ReuseRevocationCallCount);
    Assert.Equal(user.TenantId, dataStore.LastReuseTenantId);
    Assert.Equal(correlationId, dataStore.LastReuseCorrelationId);
    Assert.False(replacement.IsActive(DateTime.UtcNow));
    Assert.Equal(RefreshTokenRevocationReason.ReuseDetected, replacement.RevocationReason);
    Assert.Equal(1, dataStore.RotateCallCount);
  }

  [Fact]
  public async Task ExecuteAsync_WhenTokenWasRevokedByLogout_ShouldNotTreatItAsReuse()
  {
    var user = new User(Guid.NewGuid(), "user@institucion.edu.mx", "hash");
    var token = new RefreshToken(user.Id, "HASH:old-token", DateTime.UtcNow.AddDays(7));
    token.Revoke();
    var dataStore = new FakeRefreshTokenDataStore(token);

    await Assert.ThrowsAsync<RefreshTokenException>(() => CreateUseCase(user, dataStore).ExecuteAsync(
      new RefreshRequest { RefreshToken = "old-token" },
      Guid.NewGuid(),
      CancellationToken.None));

    Assert.Equal(0, dataStore.ReuseRevocationCallCount);
  }

  [Fact]
  public async Task ExecuteAsync_WhenTokenIsExpired_ShouldNotTreatItAsReuse()
  {
    var user = new User(Guid.NewGuid(), "user@institucion.edu.mx", "hash");
    var token = new RefreshToken(user.Id, "HASH:old-token", DateTime.UtcNow.AddMinutes(-1));
    var dataStore = new FakeRefreshTokenDataStore(token);

    await Assert.ThrowsAsync<RefreshTokenException>(() => CreateUseCase(user, dataStore).ExecuteAsync(
      new RefreshRequest { RefreshToken = "old-token" },
      Guid.NewGuid(),
      CancellationToken.None));

    Assert.Equal(0, dataStore.ReuseRevocationCallCount);
    Assert.Equal(0, dataStore.RotateCallCount);
  }

  private static RefreshUseCase CreateUseCase(User? user, FakeRefreshTokenDataStore refreshTokenDataStore)
  {
    return new RefreshUseCase(
      refreshTokenDataStore,
      new FakeRefreshTokenService(),
      new FakeUserDataStore(user),
      new FakeRoleDataStore(),
      new FakeTokenGenerator(),
      new FakePermissionDataStore());
  }

  private sealed class FakeRefreshTokenService : IRefreshTokenService
  {
    public RefreshTokenResult Generate() => new("new-refresh-token", "HASH:new-refresh-token", DateTime.UtcNow.AddDays(7));

    public string Hash(string token) => $"HASH:{token}";
  }

  private sealed class FakeRoleDataStore : IRoleDataStore
  {
    public Task<Role?> GetRoleByCodeAsync(string code, CancellationToken cancellationToken) => Task.FromResult<Role?>(null);

    public Task<IReadOnlyList<Role>> GetActiveRolesAsync(Guid userId, CancellationToken cancellationToken) =>
      Task.FromResult<IReadOnlyList<Role>>(Array.Empty<Role>());
  }

  private sealed class FakeTokenGenerator : ITokenGenerator
  {
    public TokenResult Generate(User user, IReadOnlyCollection<string> roles, IReadOnlyCollection<string> permissions) => new("new-access-token", DateTime.UtcNow.AddMinutes(5));
  }


}
