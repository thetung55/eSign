using Microsoft.EntityFrameworkCore;
using ProjectCore.Domain.Abstractions;
using ProjectCore.Domain.Entities;
using ProjectCore.Domain.Entities.Audit;
using ProjectCore.Domain.Entities.Tenant;
using ProjectCore.Domain.Enums;

namespace ProjectCore.Infrastructure.Persistence
{
    public class ApplicationDbContext : DbContext
    {
        private readonly ICurrentTenant? _currentTenant;

        public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        ICurrentTenant? currentTenant = null)
        : base(options)
        {
            _currentTenant = currentTenant;
        }
        public DbSet<User> Users => Set<User>();
        public DbSet<UserRole> UserRoles => Set<UserRole>();

        public DbSet<Role> Roles => Set<Role>();
        public DbSet<Permission> Permissions => Set<Permission>();

        public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
        public DbSet<Tenant> Tenants => Set<Tenant>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

            if (_currentTenant?.TenantId is Guid tenantId)
            {
                modelBuilder.Entity<User>().HasQueryFilter(x => x.TenantId == tenantId && x.Status == EntityStatus.Active && x.DeletedAt == null);
                modelBuilder.Entity<Role>().HasQueryFilter(x => x.TenantId == tenantId && x.Status == EntityStatus.Active && x.DeletedAt == null);
                modelBuilder.Entity<Permission>().HasQueryFilter(x => x.TenantId == tenantId && x.Status == EntityStatus.Active && x.DeletedAt == null);
                modelBuilder.Entity<UserRole>().HasQueryFilter(x => x.TenantId == tenantId && x.Status == EntityStatus.Active && x.DeletedAt == null);
                modelBuilder.Entity<RolePermission>().HasQueryFilter(x => x.TenantId == tenantId && x.Status == EntityStatus.Active && x.DeletedAt == null);
            }

            modelBuilder.Entity<Tenant>().HasQueryFilter(x => x.DeletedAt == null);
            modelBuilder.Entity<AuditLog>().HasQueryFilter(x => x.DeletedAt == null);

            base.OnModelCreating(modelBuilder);
        }
    }
}
