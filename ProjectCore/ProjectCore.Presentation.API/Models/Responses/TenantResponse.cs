namespace ProjectCore.Presentation.API.Models.Responses;

public sealed class TenantResponse
{
    public Guid Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public Guid? ParentId { get; init; }
    public int Left { get; init; }
    public int Right { get; init; }
    public int Level { get; init; }
    public bool IsDeleted { get; init; }
    public IReadOnlyList<TenantResponse> Children { get; init; } = [];
}
