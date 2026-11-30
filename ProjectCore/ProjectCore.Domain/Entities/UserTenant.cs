namespace ProjectCore.Domain.Entities;

public sealed class UserTenant
{
    public Guid UserId { get; private set; }
    public Guid TenantId { get; private set; }
    public bool IsTenantAdmin { get; private set; }
    public bool IsActive { get; private set; }

    private UserTenant() { }

    public UserTenant(Guid userId, Guid tenantId, bool isTenantAdmin = false)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("User ID is required.", nameof(userId));
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant ID is required.", nameof(tenantId));

        UserId = userId;
        TenantId = tenantId;
        IsTenantAdmin = isTenantAdmin;
        IsActive = true;
    }
}
