using MediatR;

namespace ProjectCore.Application.UseCases.Tenants.Commands;

public sealed class UpdateTenantCommand : IRequest<Unit>
{
    public Guid Id { get; init; }
    public string Code { get; init; } = default!;
    public string Name { get; init; } = default!;
    public Guid? ParentId { get; init; }
    public Guid UpdatedBy { get; init; }
}
