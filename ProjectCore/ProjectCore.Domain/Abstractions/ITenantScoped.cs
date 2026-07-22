namespace ProjectCore.Domain.Abstractions;

public interface ITenantScoped
{
    Guid TenantId { get; }
}
