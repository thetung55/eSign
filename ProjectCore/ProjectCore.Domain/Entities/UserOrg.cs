namespace ProjectCore.Domain.Entities;

public sealed class UserOrg
{
    public Guid UserId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid OrgId { get; private set; }
    public bool IsDefault { get; private set; }

    private UserOrg() { }

    public void SetDefault(bool isDefault) => IsDefault = isDefault;

    public UserOrg(Guid userId, Organization organization, bool isDefault = false)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("User ID is required.", nameof(userId));
        ArgumentNullException.ThrowIfNull(organization);

        UserId = userId;
        TenantId = organization.TenantId;
        OrgId = organization.Id;
        IsDefault = isDefault;
    }
}
