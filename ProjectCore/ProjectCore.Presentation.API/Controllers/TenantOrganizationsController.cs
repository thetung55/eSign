using System.ComponentModel.DataAnnotations;
using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectCore.Domain.Entities;
using ProjectCore.Domain.Enums;
using ProjectCore.Infrastructure.Persistence;
using ProjectCore.Presentation.API.Authentication;
using ProjectCore.Presentation.API.Models.Responses;

namespace ProjectCore.Presentation.API.Controllers;

[ApiController]
[Authorize]
[Route("api/tenant/organizations")]
public sealed class TenantOrganizationsController(TenantRequestContext scope, TenantDatabaseRouter router) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        if (scope.Membership is not { } membership)
            return Forbid();

        await using var database = await router.OpenAsync(membership, cancellationToken);
        var organizations = await database.AccessibleOrganizations(membership)
            .OrderBy(x => x.TreePath)
            .Select(x => new OrganizationOption(x.Id, x.Name, x.ParentId, x.Level))
            .ToListAsync(cancellationToken);
        var defaultOrg = await database.UserOrgs
            .Where(x => x.UserId == membership.UserId && x.IsDefault)
            .Select(x => (Guid?)x.OrgId).SingleOrDefaultAsync(cancellationToken);
        if (!organizations.Any(x => x.Id == defaultOrg))
            defaultOrg = null;

        return Ok(ApiResponse<OrganizationOptions>.Ok(new(organizations, defaultOrg)));
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateOrganizationRequest request, CancellationToken cancellationToken)
    {
        if (scope.Membership is not { IsTenantAdmin: true } actor)
            return Forbid();

        await using var database = await router.OpenAsync(actor, cancellationToken);
        Organization? parent = null;
        if (request.ParentId.HasValue)
        {
            parent = await database.Organizations.SingleOrDefaultAsync(
                x => x.Id == request.ParentId && x.Status == EntityStatus.Active, cancellationToken);
            if (parent is null)
                return NotFound(ApiResponse.Fail("Parent organization not found"));
        }
        else if (await database.Organizations.AnyAsync(x => x.ParentId == null, cancellationToken))
        {
            return Conflict(ApiResponse.Fail("This tenant already has a root organization"));
        }

        var organization = new Organization(Guid.NewGuid(), actor.TenantId, request.Name, actor.UserId, parent);
        database.Organizations.Add(organization);
        await database.SaveChangesAsync(cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<OrganizationOption>.Ok(
            new(organization.Id, organization.Name, organization.ParentId, organization.Level)));
    }

    [HttpPut("members/{userId:guid}")]
    public async Task<IActionResult> SetMemberOrganizations(
        Guid userId, SetMemberOrganizationsRequest request, CancellationToken cancellationToken)
    {
        if (scope.Membership is not { IsTenantAdmin: true } actor)
            return Forbid();

        if (!await router.ActiveMemberships(userId).AnyAsync(x => x.TenantId == actor.TenantId, cancellationToken))
            return NotFound(ApiResponse.Fail("Active tenant member not found"));

        var orgIds = request.OrgIds.ToHashSet();
        if (request.DefaultOrgId is { } defaultId && !orgIds.Contains(defaultId))
            return BadRequest(ApiResponse.Fail("The default organization must be assigned directly"));

        await using var database = await router.OpenAsync(actor, cancellationToken);
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var organizations = await database.Organizations.Where(x =>
                orgIds.Contains(x.Id) && x.Status == EntityStatus.Active)
            .ToListAsync(cancellationToken);
        if (organizations.Count != orgIds.Count)
            return BadRequest(ApiResponse.Fail("One or more organizations are unavailable in this tenant"));

        var assigned = await database.UserOrgs.Where(x => x.UserId == userId).ToListAsync(cancellationToken);
        foreach (var assignment in assigned)
        {
            if (!orgIds.Contains(assignment.OrgId))
                database.UserOrgs.Remove(assignment);
            else if (assignment.OrgId != request.DefaultOrgId)
                assignment.SetDefault(false);
        }
        await database.SaveChangesAsync(cancellationToken);

        foreach (var organization in organizations)
        {
            var assignment = assigned.Find(x => x.OrgId == organization.Id);
            if (assignment is null)
                database.UserOrgs.Add(new UserOrg(userId, organization, organization.Id == request.DefaultOrgId));
            else if (organization.Id == request.DefaultOrgId)
                assignment.SetDefault(true);
        }
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(ApiResponse.Ok("Tenant member organizations updated"));
    }

    public sealed record OrganizationOption(Guid Id, string Name, Guid? ParentId, int Level);
    public sealed record OrganizationOptions(IReadOnlyList<OrganizationOption> Organizations, Guid? DefaultOrgId);
    public sealed record CreateOrganizationRequest([Required, MaxLength(200)] string Name, Guid? ParentId);
    public sealed record SetMemberOrganizationsRequest([Required] IReadOnlyList<Guid> OrgIds, Guid? DefaultOrgId);
}
