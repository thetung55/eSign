using eSign.Domain.Entities;

namespace eSign.Presentation.API.Authentication;

public sealed class TenantRequestContext
{
    public UserTenant? Membership { get; internal set; }
    public Guid? ActiveOrgId { get; internal set; }
}
