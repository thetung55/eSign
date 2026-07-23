using MediatR;

namespace ProjectCore.Application.UseCases.Tenants.Commands;

public sealed class SoftDeleteTenantCommand : IRequest<Unit>
{
    public Guid Id { get; init; }
    public Guid DeletedBy { get; init; }
}
