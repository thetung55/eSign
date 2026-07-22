using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectCore.Domain.Abstractions;
using ProjectCore.Domain.Entities;
using ProjectCore.Domain.Entities.Audit;
using ProjectCore.Domain.Entities.Tenant;
using ProjectCore.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ProjectCore.Infrastructure.Persistence;

public abstract class BaseEntityConfiguration<TEntity, TKey>
    : IEntityTypeConfiguration<TEntity>
    where TEntity : DomainEntity<TKey>
{
    public virtual void Configure(EntityTypeBuilder<TEntity> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.CreatedDate).IsRequired();
        builder.Property(x => x.CreatedBy).IsRequired();
        builder.Property(x => x.UpdatedDate);
        builder.Property(x => x.UpdatedBy);
        builder.Property(x => x.DeletedAt);
        builder.Property(x => x.DeletedBy);
        builder.Property(x => x.Status).IsRequired();
    }
}

public sealed class TenantConfiguration : BaseEntityConfiguration<Tenant, Guid>
{
    public override void Configure(EntityTypeBuilder<Tenant> builder)
    {
        base.Configure(builder);
        builder.ToTable("Tenants");
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Code).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
        builder.Property(x => x.ParentId);
        builder.Property(x => x.Left).IsRequired();
        builder.Property(x => x.Right).IsRequired();
        builder.Property(x => x.Level).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasIndex(x => x.ParentId);
        builder.HasIndex(x => new { x.Left, x.Right });
    }
}

public sealed class AuditLogConfiguration : BaseEntityConfiguration<AuditLog, Guid>
{
    public override void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        base.Configure(builder);
        builder.ToTable("AuditLogs");
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.EntityName).IsRequired().HasMaxLength(200);
        builder.Property(x => x.EntityId).HasMaxLength(100);
        builder.Property(x => x.Action).IsRequired().HasMaxLength(100);
        builder.Property(x => x.TenantId);
        builder.Property(x => x.PerformedBy);
        builder.Property(x => x.PerformedAt).IsRequired();
        builder.Property(x => x.BeforeData).HasColumnType("nvarchar(max)");
        builder.Property(x => x.AfterData).HasColumnType("nvarchar(max)");
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.HasIndex(x => x.TenantId);
        builder.HasIndex(x => x.EntityName);
        builder.HasIndex(x => x.PerformedAt);
    }
}

public sealed class RoleConfiguration : BaseEntityConfiguration<Role, Guid>
{
    public override void Configure(EntityTypeBuilder<Role> builder)
    {
        base.Configure(builder);
        builder.ToTable("Roles");
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.TenantId).IsRequired();
        builder.OwnsOne(x => x.Name, u =>
        {
            u.Property(p => p.Value)
             .HasColumnName("Name")
             .IsRequired()
             .HasMaxLength(100);
            u.HasIndex(p => p.Value).IsUnique();
        });
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired(false);
        builder.HasIndex(x => x.TenantId);
        builder.HasMany(x => x.RolePermissions).WithOne().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
        builder.HasQueryFilter(x => x.Status == EntityStatus.Active && x.DeletedAt == null);
    }
}

public sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("RolePermissions");
        builder.HasKey(x => new { x.RoleId, x.PermissionId });
        builder.Property(x => x.TenantId).IsRequired();
        builder.HasIndex(x => x.TenantId);
    }
}

public sealed class PermissionConfiguration : BaseEntityConfiguration<Permission, Guid>
{
    public override void Configure(EntityTypeBuilder<Permission> builder)
    {
        base.Configure(builder);
        builder.ToTable("Permissions");
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.TenantId).IsRequired();
        builder.OwnsOne(x => x.Code, u =>
        {
            u.Property(p => p.Value)
             .HasColumnName("Code")
             .IsRequired()
             .HasMaxLength(100);
        });
        builder.Property(x => x.Module).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Action).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired(false);
        builder.HasIndex(x => x.TenantId);
    }
}

public sealed class UserConfiguration : BaseEntityConfiguration<User, Guid>
{
    public override void Configure(EntityTypeBuilder<User> builder)
    {
        base.Configure(builder);
        builder.ToTable("Users");
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.TenantId).IsRequired();
        builder.Property(x => x.PasswordHash).IsRequired().HasMaxLength(500);
        builder.OwnsOne(x => x.UserName, u =>
        {
            u.Property(p => p.Value)
             .HasColumnName("UserName")
             .IsRequired()
             .HasMaxLength(100);
        });
        builder.OwnsOne(x => x.Email, e =>
        {
            e.Property(p => p.Value)
             .HasColumnName("Email")
             .IsRequired()
             .HasMaxLength(150);
            e.HasIndex(p => p.Value).IsUnique();
        });
        builder.OwnsOne(x => x.FullName, f =>
        {
            f.Property(p => p.Value)
             .HasColumnName("FullName")
             .HasMaxLength(150);
        });
        builder.OwnsOne(x => x.PhoneNumber, p =>
        {
            p.Property(x => x.Value)
             .HasColumnName("PhoneNumber")
             .HasMaxLength(20);
        });
        builder.OwnsOne(x => x.Avatar, a =>
        {
            a.Property(p => p.Value)
             .HasColumnName("Avatar")
             .HasMaxLength(500);
        });
        builder.Property(x => x.Gender).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Address).HasMaxLength(255);
        builder.Property(x => x.DateOfBirth).HasColumnType("date");
        builder.HasIndex(x => x.TenantId);
        builder.HasMany(x => x.UserRoles).WithOne().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasQueryFilter(x => x.Status == EntityStatus.Active && x.DeletedAt == null);
    }
}

public sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.ToTable("UserRoles");
        builder.HasKey(x => new { x.UserId, x.RoleId });
        builder.Property(x => x.TenantId).IsRequired();
        builder.Property(x => x.AssignedAt).IsRequired();
        builder.Property(x => x.AssignedBy).IsRequired();
        builder.HasIndex(x => x.TenantId);
    }
}
