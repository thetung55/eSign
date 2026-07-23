using ProjectCore.Domain.Shared.ErrorCodes;

namespace ProjectCore.Domain.Exceptions;

public abstract class PermissionException : DomainException
{
    protected PermissionException(string message, string code) : base(message, code) { }
}

public sealed class PermissionNotFoundException : PermissionException
{
    public PermissionNotFoundException(IEnumerable<Guid> missingIds)
        : base($"Permission(s) not found: {string.Join(", ", missingIds)}", PermissionErrorCodes.NotFound) { }
}
