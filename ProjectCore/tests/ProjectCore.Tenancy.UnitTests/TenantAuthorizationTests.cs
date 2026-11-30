using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ProjectCore.Presentation.API.Authentication;
using ProjectCore.Presentation.API.Controllers;

namespace ProjectCore.Tenancy.UnitTests;

public sealed class TenantAuthorizationTests
{
    [Fact]
    public async Task TenantWorkspaceNeedsTenantContext()
    {
        var controller = new TenantWorkspaceController(new TenantRequestContext(), null!, null!);
        Assert.IsType<ForbidResult>(await controller.Summary(default));
        Assert.IsType<ForbidResult>(await controller.Organization(default));
    }

    [Fact]
    public async Task OrgHeaderWithoutTenantIsRejected()
    {
        var http = new DefaultHttpContext();
        http.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())], "test"));
        http.Request.Headers["X-Org-Id"] = Guid.NewGuid().ToString();
        var middleware = new TenantContextMiddleware(_ => throw new InvalidOperationException("Invalid scope passed"));

        await middleware.InvokeAsync(http, null!, new TenantRequestContext());

        Assert.Equal(StatusCodes.Status403Forbidden, http.Response.StatusCode);
    }

    [Fact]
    public void TenantTokenContainsTenantSpecificAdminClaimAndSession()
    {
        var service = new JwtTokenService(Options.Create(new JwtSettings
        {
            SecretKey = new string('s', 48),
            Audience = "tenant-tests",
            Issuer = "tenant-tests",
            AccessTokenExpirationMinutes = 10
        }));
        var tenant = Guid.NewGuid();
        var session = Guid.NewGuid();
        var token = service.GenerateAccessToken(Guid.NewGuid(), "member", "member@example.com", [],
            session, tenant, isSystemAdmin: false, isTenantAdmin: true);
        var principal = service.ValidateExpiredToken(token);

        Assert.NotNull(principal);
        Assert.Equal(tenant.ToString(), principal.FindFirstValue("tenant_id"));
        Assert.Equal(session.ToString(), principal.FindFirstValue("session_id"));
        Assert.True(principal.HasClaim("is_tenant_admin", "true"));
        Assert.False(principal.HasClaim("is_system_admin", "true"));
    }
}
