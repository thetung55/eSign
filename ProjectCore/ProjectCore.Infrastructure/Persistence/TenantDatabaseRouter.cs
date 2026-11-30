using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using ProjectCore.Domain.Entities;
using ProjectCore.Domain.Enums;

namespace ProjectCore.Infrastructure.Persistence;

public sealed class TenantDatabaseRouter(ApplicationDbContext master, IConfiguration configuration)
{
    public IQueryable<UserTenant> ActiveMemberships(Guid userId) =>
        from membership in master.UserTenants.AsNoTracking()
        join tenant in master.Tenants.AsNoTracking() on membership.TenantId equals tenant.Id
        join user in master.Users.AsNoTracking() on membership.UserId equals user.Id
        where membership.UserId == userId && membership.IsActive && tenant.Status == EntityStatus.Active
        select membership;

    public async Task<TenantDbContext> OpenAsync(UserTenant membership, CancellationToken cancellationToken)
    {
        if (!membership.IsActive)
            throw new InvalidOperationException("An active tenant membership is required.");

        var tenant = await master.Tenants.AsNoTracking()
            .SingleAsync(x => x.Id == membership.TenantId && x.Status == EntityStatus.Active, cancellationToken);
        var connectionString = tenant.ConnectionString ?? configuration.GetConnectionString("SharedTenantConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("SharedTenantConnection is required for tenants on the shared database.");

        var options = new DbContextOptionsBuilder<TenantDbContext>().UseSqlServer(connectionString).Options;
        return new TenantDbContext(options, tenant.Id);
    }

    public async Task<IReadOnlyList<string>> GetPermissionsAsync(UserTenant membership, CancellationToken cancellationToken)
    {
        await using var tenant = await OpenAsync(membership, cancellationToken);
        var permissionIds = await (
            from assignment in tenant.UserRoles
            join grant in tenant.RolePermissions on assignment.RoleId equals grant.RoleId
            join role in tenant.Roles on assignment.RoleId equals role.Id
            where assignment.UserId == membership.UserId && role.Status == EntityStatus.Active
            select grant.PermissionId).Distinct().ToListAsync(cancellationToken);

        return await master.Permissions.AsNoTracking()
            .Where(x => permissionIds.Contains(x.Id) && x.Status == EntityStatus.Active)
            .Select(x => x.Code.Value)
            .ToListAsync(cancellationToken);
    }
}
