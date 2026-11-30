using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectCore.Domain.Entities;
using ProjectCore.Domain.ValueObjects.User;
using ProjectCore.Infrastructure.Persistence;
using ProjectCore.Presentation.API.Authentication;
using ProjectCore.Presentation.API.Models.Responses;

namespace ProjectCore.Presentation.API.Controllers;

[ApiController]
[Route("api/tenant/members")]
[Authorize]
public sealed class TenantMembersController(
    ApplicationDbContext master, TenantDatabaseRouter router,
    TenantRequestContext scope) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        if (scope.Membership is not { IsTenantAdmin: true } actor)
            return Forbid();

        var members = await (from membership in master.UserTenants.AsNoTracking()
                             join user in master.Users.AsNoTracking() on membership.UserId equals user.Id
                             where membership.TenantId == actor.TenantId && membership.IsActive
                             orderby user.UserName.Value
                             select new TenantMemberInfo(user.Id, user.UserName.Value, user.Email.Value, membership.IsTenantAdmin))
            .ToListAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<TenantMemberInfo>>.Ok(members));
    }

    [HttpPost]
    public async Task<IActionResult> AddExistingMember(
        [FromBody] AddTenantMemberRequest request, CancellationToken cancellationToken)
    {
        if (scope.Membership is not { IsTenantAdmin: true } actor)
            return Forbid();
        var tenantId = actor.TenantId;

        var email = new Email(request.Email).Value;
        var userId = await master.Users.Where(x => x.Email.Value == email)
            .Select(x => (Guid?)x.Id).SingleOrDefaultAsync(cancellationToken);
        if (userId is null)
            return NotFound(ApiResponse.Fail("No active account found for this email"));

        var existing = await master.UserTenants.FindAsync([userId.Value, tenantId], cancellationToken);
        if (existing is not null)
            return existing.IsActive
                ? Ok(ApiResponse.Ok("Tenant member is active"))
                : Conflict(ApiResponse.Fail("Tenant membership already exists and is inactive"));

        var membership = new UserTenant(userId.Value, tenantId);
        master.UserTenants.Add(membership);
        try
        {
            await master.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            master.Entry(membership).State = EntityState.Detached;
            if (!await master.UserTenants.AnyAsync(
                    x => x.UserId == userId && x.TenantId == tenantId && x.IsActive, cancellationToken))
                throw;
        }

        return Ok(ApiResponse.Ok("Tenant member is active"));
    }

    [HttpGet("{userId:guid}/access")]
    public async Task<IActionResult> GetAccess(Guid userId, CancellationToken cancellationToken)
    {
        if (scope.Membership is not { IsTenantAdmin: true } actor)
            return Forbid();
        if (!await router.ActiveMemberships(userId).AnyAsync(x => x.TenantId == actor.TenantId, cancellationToken))
            return NotFound(ApiResponse.Fail("Active tenant member not found"));

        await using var database = await router.OpenAsync(actor, cancellationToken);
        var roleIds = await database.UserRoles.Where(x => x.UserId == userId)
            .Select(x => x.RoleId).ToListAsync(cancellationToken);
        var orgs = await database.UserOrgs.Where(x => x.UserId == userId)
            .Select(x => new { x.OrgId, x.IsDefault }).ToListAsync(cancellationToken);
        return Ok(ApiResponse<TenantMemberAccess>.Ok(new(roleIds, orgs.Select(x => x.OrgId).ToList(),
            orgs.SingleOrDefault(x => x.IsDefault)?.OrgId)));
    }

    [HttpPut("{userId:guid}/roles")]
    public async Task<IActionResult> SetRoles(Guid userId, SetTenantMemberRolesRequest request, CancellationToken cancellationToken)
    {
        if (scope.Membership is not { IsTenantAdmin: true } actor)
            return Forbid();

        if (!await router.ActiveMemberships(userId).AnyAsync(x => x.TenantId == actor.TenantId, cancellationToken))
            return NotFound(ApiResponse.Fail("Active tenant member not found"));

        await using var database = await router.OpenAsync(actor, cancellationToken);
        await using var transaction = await database.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var roleIds = request.RoleIds.ToHashSet();
        if (roleIds.Count != await database.Roles.CountAsync(x => roleIds.Contains(x.Id), cancellationToken))
            return BadRequest(ApiResponse.Fail("One or more roles are unavailable in this tenant"));

        var assigned = await database.UserRoles.Where(x => x.UserId == userId).ToListAsync(cancellationToken);
        database.UserRoles.RemoveRange(assigned.Where(x => !roleIds.Contains(x.RoleId)));
        roleIds.ExceptWith(assigned.Select(x => x.RoleId));
        foreach (var roleId in roleIds)
            database.AddUserRole(new UserRole(userId, roleId, actor.UserId));

        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(ApiResponse.Ok("Tenant member roles updated"));
    }

    public sealed record TenantMemberInfo(Guid Id, string UserName, string Email, bool IsTenantAdmin);
    public sealed record TenantMemberAccess(IReadOnlyList<Guid> RoleIds, IReadOnlyList<Guid> OrgIds, Guid? DefaultOrgId);
}

public sealed record AddTenantMemberRequest([Required, EmailAddress] string Email);
public sealed record SetTenantMemberRolesRequest([Required] IReadOnlyList<Guid> RoleIds);
