namespace ProjectCore.Application.UseCases.Tenants.Dtos;

public sealed class TenantRequestDto
{
    public string Code { get; init; } = default!;
    public string Name { get; init; } = default!;
    public Guid? ParentId { get; init; }
}

public sealed class TenantResponseDto
{
    public Guid Id { get; init; }
    public string Code { get; init; } = default!;
    public string Name { get; init; } = default!;
    public Guid? ParentId { get; init; }
    public int Left { get; init; }
    public int Right { get; init; }
    public int Level { get; init; }
    public bool IsDeleted { get; init; }
}
