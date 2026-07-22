namespace ProjectCore.Domain.Abstractions;

public interface ISoftDelete
{
    DateTime? DeletedAt { get; }

    Guid? DeletedBy { get; }

    bool IsDeleted { get; }
}
