namespace ProjectCore.Domain.Interfaces.TenantRepository;

public sealed class TenantSearch : SearchBase
{
    public Guid? ParentId { get; init; }
    public bool? IsDeleted { get; init; }
}
