using MediatR;

namespace ProjectCore.Application.UseCases.Tenants.Queries;

public sealed class GetTenantTreeQuery : IRequest<IReadOnlyList<TenantTreeItemDto>>
{
}

public sealed class TenantTreeItemDto
{
    public Guid Id { get; init; }
    public string Code { get; init; } = default!;
    public string Name { get; init; } = default!;
    public Guid? ParentId { get; init; }
    public int Left { get; init; }
    public int Right { get; init; }
    public int Level { get; init; }
    public bool IsDeleted { get; init; }
    public List<TenantTreeItemDto> Children { get; set; } = [];
}
