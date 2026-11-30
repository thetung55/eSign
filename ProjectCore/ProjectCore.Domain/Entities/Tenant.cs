namespace ProjectCore.Domain.Entities;

public sealed class Tenant : DomainEntity<Guid>
{
    public string Name { get; private set; } = null!;
    public string? ConnectionString { get; private set; }

    private Tenant() { }

    public Tenant(Guid id, string name, Guid createdBy, string? connectionString = null)
        : base(id, createdBy)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
        ConnectionString = string.IsNullOrWhiteSpace(connectionString)
            ? null
            : connectionString;
    }
}
