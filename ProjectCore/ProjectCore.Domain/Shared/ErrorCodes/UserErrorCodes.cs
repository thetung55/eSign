namespace ProjectCore.Domain.Shared.ErrorCodes;

public static class UserErrorCodes
{
    public const string NotFound = "USER:03001";
    public const string EmailExists = "USER:03002";
    public const string NameExists = "USER:03003";
    public const string AlreadyHasRole = "USER:03004";
    public const string DoesNotHaveRole = "USER:03005";
    public const string MustHaveAtLeastOneRole = "USER:03006";
    public const string InvalidLogin = "USER:03007";
}
