using ProjectCore.Domain.Shared.ErrorCodes;

namespace ProjectCore.Domain.Exceptions;

public abstract class RoleException : DomainException
{
    protected RoleException(string message, string code)
        : base(message, code)
    {
    }
}

public sealed class RoleNotFoundException : RoleException
{
    public RoleNotFoundException(Guid roleId)
        : base($"Role with ID '{roleId}' was not found.", RoleErrorCodes.NotFound)
    {
    }
}

public sealed class RoleNameAlreadyExistsException : RoleException
{
    public RoleNameAlreadyExistsException(string roleName)
        : base($"Role with name '{roleName}' already exists.", RoleErrorCodes.NameExists)
    {
    }
}

public sealed class InvalidRoleOperationException : RoleException
{
    public InvalidRoleOperationException(string message)
        : base(message, RoleErrorCodes.InUse)
    {
    }
}

public sealed class RoleInUseException : RoleException
{
    public RoleInUseException(string roleName)
        : base($"Role '{roleName}' is currently assigned to users and cannot be deleted.", RoleErrorCodes.InUse)
    {
    }
}

public sealed class CannotDeleteAdminRoleException : RoleException
{
    public CannotDeleteAdminRoleException()
        : base("The 'Admin' role cannot be deleted.", RoleErrorCodes.CannotDeleteAdmin)
    {
    }
}
