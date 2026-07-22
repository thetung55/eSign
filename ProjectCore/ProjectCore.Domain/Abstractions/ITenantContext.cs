namespace ProjectCore.Domain.Abstractions;

public interface ITenantContext
{
    Guid? TenantId { get; }

    bool IsAvailable { get; }
}
