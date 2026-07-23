using MediatR;

namespace ProjectCore.Application.UseCases.Tenants.Commands;

public sealed class RestoreTenantCommand : IRequest<Unit>
{
    public Guid Id { get; init; }
    public Guid RestoredBy { get; init; }
}
