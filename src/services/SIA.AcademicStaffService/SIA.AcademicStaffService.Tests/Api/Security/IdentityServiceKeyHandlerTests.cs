using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using SIA.AcademicStaffService.Api.Security.ServiceKeys;

namespace SIA.AcademicStaffService.Tests.Api.Security;

public sealed class IdentityServiceKeyHandlerTests
{
    [Fact]
    public async Task HandleAsync_WithCurrentKey_ShouldSucceed()
    {
        var context = await HandleAsync(new[] { "clave-actual" }, "clave-actual");

        Assert.True(context.HasSucceeded);
    }

    [Fact]
    public async Task HandleAsync_WithSecondValidKeyDuringRotation_ShouldSucceed()
    {
        var context = await HandleAsync(new[] { "clave-nueva", "clave-anterior" }, "clave-anterior");

        Assert.True(context.HasSucceeded);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("clave-incorrecta")]
    [InlineData("clave-actual-con-sufijo")]
    public async Task HandleAsync_WithMissingOrWrongKey_ShouldNotSucceed(string? providedKey)
    {
        var context = await HandleAsync(new[] { "clave-actual" }, providedKey);

        Assert.False(context.HasSucceeded);
    }

    [Fact]
    public async Task HandleAsync_WithoutConfiguredKeys_ShouldRejectEvenWithAHeader()
    {
        var context = await HandleAsync(Array.Empty<string>(), "cualquier-clave");

        Assert.False(context.HasSucceeded);
    }

    [Fact]
    public void Options_WithMoreThanTwoKeys_ShouldThrow()
    {
        var options = new ServiceKeyOptions { Keys = ["a", "b", "c"] };

        Assert.Throws<InvalidOperationException>(() => options.GetActiveKeys());
    }

    [Fact]
    public void Options_ShouldIgnoreBlankAndDuplicatedKeys()
    {
        var options = new ServiceKeyOptions { Keys = [" a ", "", "a", "   "] };

        Assert.Equal(["a"], options.GetActiveKeys());
    }

    private static async Task<AuthorizationHandlerContext> HandleAsync(string[] configuredKeys, string? providedKey)
    {
        var handler = new IdentityServiceKeyHandler(
            new ServiceKeyOptions { Keys = configuredKeys },
            NullLogger<IdentityServiceKeyHandler>.Instance);

        var httpContext = new DefaultHttpContext();

        if (providedKey is not null)
        {
            httpContext.Request.Headers[IdentityServiceKeyHandler.HeaderName] = providedKey;
        }

        var context = new AuthorizationHandlerContext(
            [new IdentityServiceKeyRequirement()],
            new ClaimsPrincipal(new ClaimsIdentity("Bearer")),
            httpContext);

        await handler.HandleAsync(context);

        return context;
    }
}
