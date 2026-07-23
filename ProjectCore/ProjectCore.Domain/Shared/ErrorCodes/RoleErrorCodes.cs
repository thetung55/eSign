namespace ProjectCore.Domain.Shared.ErrorCodes;

public static class RoleErrorCodes
{
    public const string NotFound = "ROLE:02001";
    public const string NameExists = "ROLE:02002";
    public const string InUse = "ROLE:02003";
    public const string CannotDeleteAdmin = "ROLE:02004";
}
