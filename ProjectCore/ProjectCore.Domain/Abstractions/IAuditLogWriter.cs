using ProjectCore.Domain.Entities.Audit;

namespace ProjectCore.Domain.Abstractions;

public interface IAuditLogWriter
{
    Task WriteAsync(AuditLog log, CancellationToken cancellationToken = default);

    Task WriteAsync(
        string entityName,
        string action,
        Guid? performedBy,
        string? entityId = null,
        object? before = null,
        object? after = null,
        string? notes = null,
        CancellationToken cancellationToken = default);
}
