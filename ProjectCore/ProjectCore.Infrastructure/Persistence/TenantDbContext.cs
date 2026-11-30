using Microsoft.EntityFrameworkCore;
using ProjectCore.Domain.Entities;

namespace ProjectCore.Infrastructure.Persistence;

public sealed class TenantDbContext : DbContext
{
    public Guid TenantId { get; }

    public TenantDbContext(DbContextOptions<TenantDbContext> options, Guid tenantId)
        : base(options)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("An active tenant is required.", nameof(tenantId));

        TenantId = tenantId;
    }

    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<UserOrg> UserOrgs => Set<UserOrg>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var organizations = modelBuilder.Entity<Organization>();
        organizations.HasKey(x => new { x.TenantId, x.Id });
        organizations.HasIndex(x => x.TenantId).IsUnique().HasFilter("[ParentId] IS NULL");
        organizations.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(x => new { x.TenantId, x.ParentId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        organizations.HasQueryFilter(x => x.TenantId == TenantId);

        var userOrgs = modelBuilder.Entity<UserOrg>();
        userOrgs.HasKey(x => new { x.TenantId, x.UserId, x.OrgId });
        userOrgs.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(x => new { x.TenantId, x.OrgId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        userOrgs.HasIndex(x => new { x.TenantId, x.UserId })
            .IsUnique()
            .HasFilter("[IsDefault] = 1");
        userOrgs.HasQueryFilter(x => x.TenantId == TenantId);

        var roles = modelBuilder.Entity<Role>();
        new RoleConfiguration().Configure(roles);
        roles.HasQueryFilter(x => EF.Property<Guid>(x, nameof(TenantId)) == TenantId);

        var rolePermissions = modelBuilder.Entity<RolePermission>();
        new RolePermissionConfiguration().Configure(rolePermissions);
        rolePermissions.Property<Guid>(nameof(TenantId));
        rolePermissions.HasKey(nameof(TenantId), nameof(RolePermission.RoleId), nameof(RolePermission.PermissionId));
        roles.HasMany(x => x.RolePermissions)
            .WithOne()
            .HasForeignKey(nameof(TenantId), nameof(RolePermission.RoleId))
            .OnDelete(DeleteBehavior.Cascade);
        rolePermissions.HasQueryFilter(x => EF.Property<Guid>(x, nameof(TenantId)) == TenantId);

        var userRoles = modelBuilder.Entity<UserRole>();
        new UserRoleConfiguration().Configure(userRoles);
        userRoles.Property<Guid>(nameof(TenantId));
        userRoles.HasKey(nameof(TenantId), nameof(UserRole.UserId), nameof(UserRole.RoleId));
        userRoles.HasOne<Role>()
            .WithMany()
            .HasForeignKey(nameof(TenantId), nameof(UserRole.RoleId))
            .OnDelete(DeleteBehavior.Restrict);
        userRoles.HasQueryFilter(x => EF.Property<Guid>(x, nameof(TenantId)) == TenantId);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ValidateTenantWrites();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ValidateTenantWrites();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    public void AddRole(Role role)
    {
        Entry(role).Property(nameof(TenantId)).CurrentValue = TenantId;
        Roles.Add(role);
    }

    public void AddUserRole(UserRole assignment)
    {
        Entry(assignment).Property(nameof(TenantId)).CurrentValue = TenantId;
        UserRoles.Add(assignment);
    }

    private void ValidateTenantWrites()
    {
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
                continue;

            var tenant = entry.Property(nameof(TenantId));
            if (!Equals(tenant.CurrentValue, TenantId) || !Equals(tenant.OriginalValue, TenantId))
                throw new InvalidOperationException("The write is outside the active tenant.");
        }
    }
}
