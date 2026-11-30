using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ProjectCore.Infrastructure.Persistence;

namespace ProjectCore.Presentation.API.Authentication;

public sealed class TenantContextMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext http, TenantDatabaseRouter router, TenantRequestContext scope)
    {
        if (http.User.Identity?.IsAuthenticated != true)
        {
            await next(http);
            return;
        }

        var tenantClaim = http.User.FindFirstValue("tenant_id");
        var hasOrgHeader = http.Request.Headers.TryGetValue("X-Org-Id", out var requestedOrg);
        if (tenantClaim is not null)
        {
            if (!Guid.TryParse(tenantClaim, out var tenantId) ||
                !Guid.TryParse(http.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            {
                http.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }

            scope.Membership = await router.ActiveMemberships(userId)
                .SingleOrDefaultAsync(x => x.TenantId == tenantId, http.RequestAborted);
            if (scope.Membership is null)
            {
                http.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
        }

        if (hasOrgHeader)
        {
            if (scope.Membership is null || requestedOrg.Count != 1 || !Guid.TryParse(requestedOrg[0], out var orgId))
            {
                http.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }

            await using var database = await router.OpenAsync(scope.Membership, http.RequestAborted);
            if (!await database.AccessibleOrganizations(scope.Membership).AnyAsync(o => o.Id == orgId, http.RequestAborted))
            {
                http.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }

            scope.ActiveOrgId = orgId;
        }

        await next(http);
    }
}
