using Microsoft.EntityFrameworkCore;
using ProjectCore.Domain.Entities;
using ProjectCore.Domain.Enums;

namespace ProjectCore.Infrastructure.Persistence;

public static class TenantOrganizationQueries
{
    public static IQueryable<Organization> AccessibleOrganizations(this TenantDbContext database, UserTenant membership)
    {
        if (membership.TenantId != database.TenantId || !membership.IsActive)
            throw new InvalidOperationException("An active membership for the current tenant is required.");

        var organizations = database.Organizations.Where(org => org.Status == EntityStatus.Active);
        if (membership.IsTenantAdmin)
            return organizations;

        return organizations.Where(org =>
            (from assignment in database.UserOrgs
             join granted in organizations on assignment.OrgId equals granted.Id
             where assignment.UserId == membership.UserId && org.TreePath.StartsWith(granted.TreePath)
             select assignment).Any());
    }
}
