using System.Text.Json;
using ProjectCore.Domain.Abstractions;
using ProjectCore.Domain.Entities.Audit;

namespace ProjectCore.Infrastructure.Persistence;

public sealed class AuditLogWriter : IAuditLogWriter
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentTenant _currentTenant;

    public AuditLogWriter(ApplicationDbContext context, ICurrentTenant currentTenant)
    {
        _context = context;
        _currentTenant = currentTenant;
    }

    public async Task WriteAsync(AuditLog log, CancellationToken cancellationToken = default)
    {
        await _context.AuditLogs.AddAsync(log, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public Task WriteAsync(
        string entityName,
        string action,
        Guid? performedBy,
        string? entityId = null,
        object? before = null,
        object? after = null,
        string? notes = null,
        CancellationToken cancellationToken = default)
    {
        var log = new AuditLog(
            Guid.NewGuid(),
            entityName,
            action,
            performedBy,
            _currentTenant.TenantId,
            entityId,
            before is null ? null : JsonSerializer.Serialize(before),
            after is null ? null : JsonSerializer.Serialize(after),
            notes);

        return WriteAsync(log, cancellationToken);
    }
}
