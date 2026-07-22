using System.Security.Claims;
using ProjectCore.Domain.Abstractions;

namespace ProjectCore.Presentation.API.Authentication;

public sealed class CurrentTenantAccessor : ICurrentTenant
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentTenantAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? TenantId
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.User.FindFirstValue("tenant_id");
            return Guid.TryParse(value, out var tenantId) ? tenantId : null;
        }
    }

    public bool IsAvailable => TenantId.HasValue;
}
