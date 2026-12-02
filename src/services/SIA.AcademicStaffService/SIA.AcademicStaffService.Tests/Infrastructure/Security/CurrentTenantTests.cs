using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using SIA.BuildingBlocks.Application.Tenancy;
using SIA.BuildingBlocks.WebApi.Tenancy;

namespace SIA.AcademicStaffService.Tests.Infrastructure.Security;

public sealed class CurrentTenantTests
{
    [Fact]
    public void TenantId_ShouldComeFromTheTokenClaim()
    {
        var tenantId = Guid.NewGuid();
        var currentTenant = Create(new TenantScope(), tenantId.ToString());

        Assert.Equal(tenantId, currentTenant.TenantId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("no-es-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public void TenantId_WithoutValidClaim_ShouldBeNull(string? claimValue)
    {
        Assert.Null(Create(new TenantScope(), claimValue).TenantId);
    }

    [Fact]
    public void TenantScope_ShouldOverrideClaimAndRestoreOnDispose()
    {
        var claimTenant = Guid.NewGuid();
        var scopedTenant = Guid.NewGuid();
        var tenantScope = new TenantScope();
        var currentTenant = Create(tenantScope, claimTenant.ToString());

        using (tenantScope.Begin(scopedTenant))
        {
            Assert.Equal(scopedTenant, currentTenant.TenantId);
        }

        Assert.Equal(claimTenant, currentTenant.TenantId);
    }

    [Fact]
    public void TenantScope_ShouldRestoreOuterScopeWhenNested()
    {
        var outer = Guid.NewGuid();
        var inner = Guid.NewGuid();
        var tenantScope = new TenantScope();

        using (tenantScope.Begin(outer))
        {
            using (tenantScope.Begin(inner))
            {
                Assert.Equal(inner, tenantScope.Current);
            }

            Assert.Equal(outer, tenantScope.Current);
        }

        Assert.Null(tenantScope.Current);
    }

    [Fact]
    public void TenantScope_WithEmptyTenant_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() => new TenantScope().Begin(Guid.Empty));
    }

    private static HttpCurrentTenant Create(TenantScope tenantScope, string? claimValue)
    {
        var claims = claimValue is null
            ? Array.Empty<Claim>()
            : [new Claim(HttpCurrentTenant.TenantClaimType, claimValue)];

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer"))
        };

        return new HttpCurrentTenant(tenantScope, new HttpContextAccessor { HttpContext = httpContext });
    }
}
