namespace ProjectCore.Domain.Entities;

public sealed class Organization : DomainEntity<Guid>
{
    public Guid TenantId { get; private set; }
    public Guid? ParentId { get; private set; }
    public string Name { get; private set; } = null!;
    public string TreePath { get; private set; } = null!;
    public int Level { get; private set; }

    private Organization() { }

    public Organization(Guid id, Guid tenantId, string name, Guid createdBy, Organization? parent = null)
        : base(id, createdBy)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Organization ID is required.", nameof(id));
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant ID is required.", nameof(tenantId));
        if (parent is not null && (parent.TenantId != tenantId || parent.Id == id))
            throw new ArgumentException("The parent must be a different organization in the same tenant.", nameof(parent));

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        TenantId = tenantId;
        ParentId = parent?.Id;
        Name = name.Trim();
        TreePath = $"{parent?.TreePath ?? "/"}{Id:N}/";
        Level = parent is null ? 0 : parent.Level + 1;
    }

    public void Rename(string name, Guid updatedBy)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
        MarkUpdated(updatedBy);
    }
}
