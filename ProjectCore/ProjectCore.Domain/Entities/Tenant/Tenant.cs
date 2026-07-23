using ProjectCore.Domain.Entities;

namespace ProjectCore.Domain.Entities.Tenant;

public class Tenant : DomainEntity<Guid>
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public Guid? ParentId { get; private set; }
    public int Left { get; private set; }
    public int Right { get; private set; }
    public int Level { get; private set; }

    protected Tenant() { }

    public Tenant(Guid id, string code, string name, Guid createdBy, Guid? parentId = null)
        : base(id, createdBy)
    {
        Code = code.Trim();
        Name = name.Trim();
        ParentId = parentId;
        Left = 0;
        Right = 0;
        Level = 0;
    }

    public void UpdateDetails(string code, string name, Guid? parentId, Guid updatedBy)
    {
        Code = code.Trim();
        Name = name.Trim();
        ParentId = parentId;
        MarkUpdated(updatedBy);
    }

    public void SetHierarchy(int left, int right, int level, Guid updatedBy)
    {
        Left = left;
        Right = right;
        Level = level;
        MarkUpdated(updatedBy);
    }

    public void ChangeParent(Guid? parentId, Guid updatedBy)
    {
        ParentId = parentId;
        MarkUpdated(updatedBy);
    }

    public void Restore(Guid restoredBy)
    {
        base.Restore(restoredBy);
    }
}
