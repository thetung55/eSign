using ProjectCore.Domain.Abstractions;

namespace ProjectCore.Infrastructure.Persistence;

public sealed class CurrentTenantAccessor : ICurrentTenant
{
    private static readonly AsyncLocal<Guid?> _tenantId = new();

    public Guid? TenantId => _tenantId.Value;

    public bool IsAvailable => TenantId.HasValue;

    public static void SetTenant(Guid? tenantId)
    {
        _tenantId.Value = tenantId;
    }
}
