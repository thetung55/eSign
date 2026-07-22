using ProjectCore.Domain.Entities.Audit;

namespace ProjectCore.Domain.Abstractions;

public interface IAuditLogWriter
{
    Task WriteAsync(AuditLog log, CancellationToken cancellationToken = default);
}
