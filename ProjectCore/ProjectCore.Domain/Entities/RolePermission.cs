namespace ProjectCore.Domain.Entities
{
    public class RolePermission : DomainEntity<Guid>
    {
        public Guid TenantId { get; private set; }
        public Guid RoleId { get; private set; }
        public Guid PermissionId { get; private set; }

        protected RolePermission() { }

        internal RolePermission(Guid roleId, Guid tenantId, Guid permissionId, Guid id, Guid createdBy) : base(id, createdBy)
        {
            TenantId = tenantId;
            RoleId = roleId;
            PermissionId = permissionId;
        }

        internal RolePermission(Guid roleId, Guid tenantId, Guid permissionId, Guid createdBy)
        {
            Id = Guid.NewGuid();
            TenantId = tenantId;
            RoleId = roleId;
            PermissionId = permissionId;
            CreatedBy = createdBy;
            CreatedDate = DateTime.UtcNow;
        }
    }

}
