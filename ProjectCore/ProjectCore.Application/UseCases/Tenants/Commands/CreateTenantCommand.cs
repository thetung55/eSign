using MediatR;

namespace ProjectCore.Application.UseCases.Tenants.Commands;

public sealed class CreateTenantCommand : IRequest<Guid>
{
    public string Code { get; init; } = default!;
    public string Name { get; init; } = default!;
    public Guid? ParentId { get; init; }
    public Guid CreatedBy { get; init; }
}
