using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectCore.Domain.Entities;
using ProjectCore.Infrastructure.Persistence;
using ProjectCore.Presentation.API.Authentication;
using ProjectCore.Presentation.API.Models.Responses;

namespace ProjectCore.Presentation.API.Controllers;

[ApiController]
[Authorize]
[Route("api/tenant/workspace")]
public sealed class TenantWorkspaceController(
    TenantRequestContext scope, TenantDatabaseRouter router, ApplicationDbContext master) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Summary(CancellationToken cancellationToken)
    {
        if (scope.Membership is not { } membership ||
            !await CanUseAsync(membership, "TENANTWORKSPACE.SUMMARY", cancellationToken))
            return Forbid();

        var tenant = await master.Tenants.Where(x => x.Id == membership.TenantId)
            .Select(x => new WorkspaceInfo(x.Id, x.Name, false)).SingleAsync(cancellationToken);
        return Ok(ApiResponse<WorkspaceInfo>.Ok(tenant));
    }

    [HttpGet("organization")]
    public async Task<IActionResult> Organization(CancellationToken cancellationToken)
    {
        if (scope.Membership is not { } membership || scope.ActiveOrgId is not { } orgId)
            return Forbid();

        var permissions = membership.IsTenantAdmin ? [] : await router.GetPermissionsAsync(membership, cancellationToken);
        if (!membership.IsTenantAdmin && !permissions.Contains("TENANTWORKSPACE.ORGANIZATION"))
            return Forbid();
        var canEdit = membership.IsTenantAdmin || permissions.Contains("TENANTWORKSPACE.RENAMEORGANIZATION");
        await using var database = await router.OpenAsync(membership, cancellationToken);
        var org = await database.AccessibleOrganizations(membership).Where(x => x.Id == orgId)
            .Select(x => new WorkspaceInfo(x.Id, x.Name, canEdit)).SingleOrDefaultAsync(cancellationToken);
        return org is null ? Forbid() : Ok(ApiResponse<WorkspaceInfo>.Ok(org));
    }

    [HttpPatch("organization")]
    public async Task<IActionResult> RenameOrganization(RenameOrganizationRequest request, CancellationToken cancellationToken)
    {
        if (scope.Membership is not { } membership || scope.ActiveOrgId is not { } orgId ||
            !await CanUseAsync(membership, "TENANTWORKSPACE.RENAMEORGANIZATION", cancellationToken))
            return Forbid();

        await using var database = await router.OpenAsync(membership, cancellationToken);
        var org = await database.AccessibleOrganizations(membership).SingleOrDefaultAsync(x => x.Id == orgId, cancellationToken);
        if (org is null)
            return Forbid();

        org.Rename(request.Name, membership.UserId);
        await database.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<WorkspaceInfo>.Ok(new(org.Id, org.Name, true)));
    }

    private async Task<bool> CanUseAsync(UserTenant membership, string permission,
        CancellationToken cancellationToken) =>
        membership.IsTenantAdmin || (await router.GetPermissionsAsync(membership, cancellationToken)).Contains(permission);

    public sealed record WorkspaceInfo(Guid Id, string Name, bool CanEdit);
    public sealed record RenameOrganizationRequest([Required, MaxLength(200)] string Name);
}
