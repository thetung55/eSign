using ProjectCore.Domain.Entities;

namespace ProjectCore.Domain.Entities.Audit;

public class AuditLog : DomainEntity<Guid>
{
    public string EntityName { get; private set; } = string.Empty;
    public string? EntityId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public Guid? TenantId { get; private set; }
    public Guid? PerformedBy { get; private set; }
    public DateTime PerformedAt { get; private set; }
    public string? BeforeData { get; private set; }
    public string? AfterData { get; private set; }
    public string? Notes { get; private set; }

    protected AuditLog() { }

    public AuditLog(
        Guid id,
        string entityName,
        string action,
        Guid? performedBy,
        Guid? tenantId,
        string? entityId = null,
        string? beforeData = null,
        string? afterData = null,
        string? notes = null)
        : base(id, performedBy ?? Guid.Empty)
    {
        EntityName = entityName;
        Action = action;
        PerformedBy = performedBy;
        TenantId = tenantId;
        EntityId = entityId;
        BeforeData = beforeData;
        AfterData = afterData;
        Notes = notes;
        PerformedAt = DateTime.UtcNow;
    }
}
