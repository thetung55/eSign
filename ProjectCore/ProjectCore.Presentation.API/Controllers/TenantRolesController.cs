using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectCore.Domain.Entities;
using ProjectCore.Domain.Enums;
using ProjectCore.Domain.ValueObjects.Role;
using ProjectCore.Infrastructure.Persistence;
using ProjectCore.Presentation.API.Authentication;
using ProjectCore.Presentation.API.Models.Requests;
using ProjectCore.Presentation.API.Models.Responses;

namespace ProjectCore.Presentation.API.Controllers;

[ApiController]
[Authorize]
[Route("api/tenant/roles")]
public sealed class TenantRolesController(
    TenantRequestContext scope, TenantDatabaseRouter router, ApplicationDbContext master) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        if (scope.Membership is not { IsTenantAdmin: true } actor)
            return Forbid();

        await using var database = await router.OpenAsync(actor, cancellationToken);
        var roles = await database.Roles.AsNoTracking().Include(x => x.RolePermissions)
            .OrderBy(x => x.Name.Value).ToListAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<TenantRoleInfo>>.Ok(roles.Select(ToInfo).ToList()));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        if (scope.Membership is not { IsTenantAdmin: true } actor)
            return Forbid();

        await using var database = await router.OpenAsync(actor, cancellationToken);
        var role = await database.Roles.AsNoTracking().Include(x => x.RolePermissions)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        return role is null
            ? NotFound(ApiResponse.Fail("Role not found"))
            : Ok(ApiResponse<TenantRoleInfo>.Ok(ToInfo(role)));
    }

    [HttpGet("permissions")]
    public async Task<IActionResult> GetPermissionCatalog(CancellationToken cancellationToken)
    {
        if (scope.Membership is not { IsTenantAdmin: true })
            return Forbid();

        var permissions = await master.Permissions.AsNoTracking().Where(x => x.Status == EntityStatus.Active)
            .OrderBy(x => x.Code.Value).Select(x => new TenantPermissionInfo(x.Id, x.Code.Value, x.Description))
            .ToListAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<TenantPermissionInfo>>.Ok(permissions));
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateRoleRequest request, CancellationToken cancellationToken)
    {
        if (scope.Membership is not { IsTenantAdmin: true } actor)
            return Forbid();

        var permissionIds = request.PermissionIds?.ToHashSet() ?? [];
        if (!await AreActivePermissionsAsync(permissionIds, cancellationToken))
            return BadRequest(ApiResponse.Fail("One or more permissions are unavailable"));

        await using var database = await router.OpenAsync(actor, cancellationToken);
        var name = new RoleName(request.RoleName);
        if (await database.Roles.AnyAsync(x => x.Name.Value == name.Value, cancellationToken))
            return Conflict(ApiResponse.Fail("A role with this name already exists"));

        var role = new Role(Guid.NewGuid(), name, request.Description, actor.UserId);
        database.AddRole(role);
        foreach (var permissionId in permissionIds)
            role.AddPermission(permissionId, actor.UserId);
        await database.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = role.Id }, ApiResponse<TenantRoleInfo>.Ok(ToInfo(role)));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateRoleRequest request, CancellationToken cancellationToken)
    {
        if (scope.Membership is not { IsTenantAdmin: true } actor)
            return Forbid();

        await using var database = await router.OpenAsync(actor, cancellationToken);
        var role = await database.Roles.Include(x => x.RolePermissions)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (role is null)
            return NotFound(ApiResponse.Fail("Role not found"));

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            var name = new RoleName(request.Name);
            if (await database.Roles.AnyAsync(x => x.Id != id && x.Name.Value == name.Value, cancellationToken))
                return Conflict(ApiResponse.Fail("A role with this name already exists"));
        }

        if (request.PermissionIds is { } ids)
        {
            var permissionIds = ids.ToHashSet();
            if (!await AreActivePermissionsAsync(permissionIds, cancellationToken))
                return BadRequest(ApiResponse.Fail("One or more permissions are unavailable"));

            foreach (var removed in role.RolePermissions.Where(x => !permissionIds.Contains(x.PermissionId)).ToList())
                role.RemovePermission(removed.PermissionId);
            foreach (var permissionId in permissionIds)
                role.AddPermission(permissionId, actor.UserId);
        }

        role.UpdateDetails(request.Name, request.Description, actor.UserId);
        await database.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<TenantRoleInfo>.Ok(ToInfo(role)));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (scope.Membership is not { IsTenantAdmin: true } actor)
            return Forbid();

        await using var database = await router.OpenAsync(actor, cancellationToken);
        var role = await database.Roles.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (role is null)
            return NotFound(ApiResponse.Fail("Role not found"));

        if (await database.UserRoles.AnyAsync(x => x.RoleId == id, cancellationToken))
            return Conflict(ApiResponse.Fail("Remove member assignments before deleting this role"));

        database.Roles.Remove(role);
        await database.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse.Ok("Role deleted"));
    }

    private async Task<bool> AreActivePermissionsAsync(HashSet<Guid> ids, CancellationToken cancellationToken) =>
        ids.Count == 0 || ids.Count == await master.Permissions.CountAsync(
            x => ids.Contains(x.Id) && x.Status == EntityStatus.Active, cancellationToken);

    private static TenantRoleInfo ToInfo(Role role) =>
        new(role.Id, role.Name.Value, role.Description, role.RolePermissions.Select(x => x.PermissionId).ToArray());

    public sealed record TenantRoleInfo(Guid Id, string Name, string? Description, IReadOnlyList<Guid> PermissionIds);
    public sealed record TenantPermissionInfo(Guid Id, string Code, string? Description);
}
