using System.Security.Claims;

namespace ProjectCore.Presentation.API.Authentication;

public interface IJwtTokenService
{
    string GenerateAccessToken(
        Guid userId,
        Guid tenantId,
        string userName,
        string email,
        IReadOnlyList<string> permissions);

    string GenerateRefreshToken();

    ClaimsPrincipal? ValidateExpiredToken(string token);
}
