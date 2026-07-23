using ProjectCore.Domain.Shared.ErrorCodes;

namespace ProjectCore.Domain.Exceptions;

public abstract class UserDomainException : DomainException
{
    protected UserDomainException(string message, string code)
        : base(message, code)
    {
    }
}

public sealed class UserAlreadyHasRoleException : UserDomainException
{
    public UserAlreadyHasRoleException()
        : base("User already has this role.", UserErrorCodes.AlreadyHasRole) { }
}

public sealed class UserDoesNotHaveRoleException : UserDomainException
{
    public UserDoesNotHaveRoleException()
        : base("User does not have this role.", UserErrorCodes.DoesNotHaveRole) { }
}

public sealed class UserMustHaveAtLeastOneRoleException : UserDomainException
{
    public UserMustHaveAtLeastOneRoleException()
        : base("User must have at least one role.", UserErrorCodes.MustHaveAtLeastOneRole) { }
}

public sealed class UserEmailAlreadyExistsException : UserDomainException
{
    public UserEmailAlreadyExistsException(string email)
        : base($"User with email '{email}' already exists.", UserErrorCodes.EmailExists) { }
}

public sealed class UserNameAlreadyExistsException : UserDomainException
{
    public UserNameAlreadyExistsException(string userName)
        : base($"User with username '{userName}' already exists.", UserErrorCodes.NameExists) { }
}

public sealed class UserNotFoundException : UserDomainException
{
    public UserNotFoundException() : base("User not found!", UserErrorCodes.NotFound) { }
}

public sealed class InvalidLoginException : DomainException
{
    public InvalidLoginException()
        : base("Invalid username/email or password.", UserErrorCodes.InvalidLogin) { }
}

