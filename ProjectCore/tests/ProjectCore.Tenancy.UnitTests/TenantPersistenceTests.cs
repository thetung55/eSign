using Microsoft.EntityFrameworkCore;
using ProjectCore.Domain.Entities;
using ProjectCore.Domain.ValueObjects.Role;
using ProjectCore.Infrastructure.Persistence;

namespace ProjectCore.Tenancy.UnitTests;

public sealed class TenantPersistenceTests
{
    [Fact]
    public void ChildUsesItsParentPathAndRejectsCrossTenantParent()
    {
        var tenant = Guid.NewGuid();
        var actor = Guid.NewGuid();
        var root = new Organization(Guid.NewGuid(), tenant, "Root", actor);
        var child = new Organization(Guid.NewGuid(), tenant, "Branch", actor, root);

        Assert.Equal($"/{root.Id:N}/{child.Id:N}/", child.TreePath);
        Assert.Equal(root.Id, child.ParentId);
        Assert.Equal(1, child.Level);
        Assert.Throws<ArgumentException>(() => new Organization(Guid.NewGuid(), Guid.NewGuid(), "Other", actor, root));
    }

    [Fact]
    public void TenantAdminMembershipIsScopedToOneTenant()
    {
        var user = Guid.NewGuid();
        var adminMembership = new UserTenant(user, Guid.NewGuid(), isTenantAdmin: true);
        var regularMembership = new UserTenant(user, Guid.NewGuid());

        Assert.True(adminMembership.IsActive);
        Assert.True(adminMembership.IsTenantAdmin);
        Assert.False(regularMembership.IsTenantAdmin);
        Assert.NotEqual(adminMembership.TenantId, regularMembership.TenantId);
    }

    [Fact]
    public void RoleAndGrantsCarryTheTenantKey()
    {
        using var database = CreateTenantDb(Guid.NewGuid());
        var actor = Guid.NewGuid();
        var role = new Role(Guid.NewGuid(), new RoleName("Reader"), actor);

        database.AddRole(role);
        role.AddPermission(Guid.NewGuid(), actor);
        database.AddUserRole(new UserRole(Guid.NewGuid(), role.Id, actor));
        database.ChangeTracker.DetectChanges();

        Assert.All(database.ChangeTracker.Entries(), entry =>
            Assert.Equal(database.TenantId, entry.Property("TenantId").CurrentValue));
    }

    [Fact]
    public void TenantDatabaseDoesNotMapMasterCatalogs()
    {
        using var database = CreateTenantDb(Guid.NewGuid());
        Assert.Null(database.Model.FindEntityType(typeof(User)));
        Assert.Null(database.Model.FindEntityType(typeof(Permission)));
        Assert.Null(database.Model.FindEntityType(typeof(UserTenant)));
    }

    [Fact]
    public void MasterDatabaseDoesNotMapTenantRoles()
    {
        using var database = new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer().Options);
        Assert.Null(database.Model.FindEntityType(typeof(Role)));
        Assert.Null(database.Model.FindEntityType(typeof(RolePermission)));
        Assert.Null(database.Model.FindEntityType(typeof(UserRole)));
        Assert.NotNull(database.Model.FindEntityType(typeof(Permission)));
    }

    [Fact]
    public async Task CrossTenantWriteIsRejectedBeforeDatabaseIo()
    {
        await using var database = CreateTenantDb(Guid.NewGuid());
        database.Organizations.Add(new Organization(Guid.NewGuid(), Guid.NewGuid(), "Other", Guid.NewGuid()));
        await Assert.ThrowsAsync<InvalidOperationException>(() => database.SaveChangesAsync());
    }

    [Fact]
    public void RootGrantQueryTranslatesWithTenantAndPathFilters()
    {
        using var database = CreateTenantDb(Guid.NewGuid());
        var membership = new UserTenant(Guid.NewGuid(), database.TenantId);
        var sql = database.AccessibleOrganizations(membership).ToQueryString();

        Assert.Contains("TenantId", sql);
        Assert.Contains("TreePath", sql);
        Assert.Contains("UserOrgs", sql);
        Assert.Throws<InvalidOperationException>(() =>
            database.AccessibleOrganizations(new UserTenant(membership.UserId, Guid.NewGuid())));
    }

    private static TenantDbContext CreateTenantDb(Guid tenantId) =>
        new(new DbContextOptionsBuilder<TenantDbContext>().UseSqlServer().Options, tenantId);
}
