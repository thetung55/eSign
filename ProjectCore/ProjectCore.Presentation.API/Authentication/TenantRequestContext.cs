using ProjectCore.Domain.Entities;

namespace ProjectCore.Presentation.API.Authentication;

public sealed class TenantRequestContext
{
    public UserTenant? Membership { get; internal set; }
    public Guid? ActiveOrgId { get; internal set; }
}
