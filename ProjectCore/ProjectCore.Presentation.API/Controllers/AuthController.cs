using System.Collections.Concurrent;
using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectCore.Application.Logging;
using ProjectCore.Application.UseCases.Users.Commands.Login;
using ProjectCore.Presentation.API.Authentication;
using ProjectCore.Presentation.API.Models.Requests;
using ProjectCore.Domain.Shared.ErrorCodes;
using ProjectCore.Domain.Shared.RequestResponse;
using ProjectCore.Presentation.API.Models.Responses;

namespace ProjectCore.Presentation.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ILogger<AuthController> _logger;

    private static readonly ConcurrentDictionary<string, RefreshTokenEntry> _refreshTokens = new();

    public AuthController(IMediator mediator, IJwtTokenService jwtTokenService, ILogger<AuthController> logger)
    {
        _mediator = mediator;
        _jwtTokenService = jwtTokenService;
        _logger = logger;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new LoginUserCommand
        {
            UserNameOrEmail = request.UserNameOrEmail,
            Password        = request.Password,
        }, cancellationToken);

        var accessToken  = _jwtTokenService.GenerateAccessToken(
            result.UserId, result.TenantId, result.UserName, result.Email, result.Permissions);
        var refreshToken = _jwtTokenService.GenerateRefreshToken();

        _refreshTokens[refreshToken] = new RefreshTokenEntry
        {
            UserId      = result.UserId,
            TenantId    = result.TenantId,
            UserName    = result.UserName,
            Email       = result.Email,
            Permissions = result.Permissions,
            ExpiresAt   = DateTime.UtcNow.AddDays(7),
        };

        _logger.LogInformation(LogEvents.AuthLoginSuccess,
            "Token issued. UserId={UserId} UserName={UserName} TenantId={TenantId}",
            result.UserId, result.UserName, result.TenantId);

        return Ok(new BaseResponse<LoginResponse>("AUTH:00000", new LoginResponse
        {
            AccessToken  = accessToken,
            RefreshToken = refreshToken,
            User = new AuthUserInfo
            {
                Id          = result.UserId,
                UserName    = result.UserName,
                Email       = result.Email,
                Permissions = result.Permissions,
            },
        }));
    }

    [HttpPost("refresh")]
    public IActionResult Refresh([FromBody] RefreshTokenRequest request)
    {
        var principal = _jwtTokenService.ValidateExpiredToken(request.AccessToken);
        if (principal is null)
        {
            _logger.LogWarning(LogEvents.AuthViolation,
                "Token refresh rejected — invalid access token.");
            return Unauthorized(new BaseResponse("AUTH:00002"));
        }

        if (!_refreshTokens.TryGetValue(request.RefreshToken, out var entry) ||
            entry.ExpiresAt < DateTime.UtcNow)
        {
            _refreshTokens.TryRemove(request.RefreshToken, out _);
            _logger.LogWarning(LogEvents.AuthViolation,
                "Token refresh rejected — invalid or expired refresh token. UserId={UserId}",
                principal.FindFirstValue(ClaimTypes.NameIdentifier));
            return Unauthorized(new BaseResponse("AUTH:00003"));
        }

        var newAccessToken  = _jwtTokenService.GenerateAccessToken(
            entry.UserId, entry.TenantId, entry.UserName, entry.Email, entry.Permissions);
        var newRefreshToken = _jwtTokenService.GenerateRefreshToken();

        _refreshTokens.TryRemove(request.RefreshToken, out _);
        _refreshTokens[newRefreshToken] = entry with { ExpiresAt = DateTime.UtcNow.AddDays(7) };

        _logger.LogInformation(LogEvents.AuthTokenRefreshed,
            "Token refreshed. UserId={UserId} UserName={UserName} TenantId={TenantId}",
            entry.UserId, entry.UserName, entry.TenantId);

        return Ok(new BaseResponse<RefreshTokenResponse>("AUTH:00000", new RefreshTokenResponse
        {
            AccessToken  = newAccessToken,
            RefreshToken = newRefreshToken,
        }));
    }

    [HttpGet("me")]
    [Authorize]
    public IActionResult Me()
    {
        return Ok(new BaseResponse<AuthUserInfo>("AUTH:00000", new AuthUserInfo
        {
            Id          = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
            UserName    = User.FindFirstValue(ClaimTypes.Name)!,
            Email       = User.FindFirstValue(ClaimTypes.Email)!,
            Permissions = User.FindAll("permission").Select(c => c.Value).ToList(),
        }));
    }

    [HttpPost("logout")]
    [Authorize]
    public IActionResult Logout([FromBody] LogoutRequest? request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (request?.RefreshToken is not null)
            _refreshTokens.TryRemove(request.RefreshToken, out _);

        _logger.LogInformation(LogEvents.AuthLogout,
            "User logged out. UserId={UserId}", userId);

        return Ok(new BaseResponse("AUTH:00000"));
    }

    private sealed record RefreshTokenEntry
    {
        public Guid UserId { get; init; }
        public Guid TenantId { get; init; }
        public string UserName { get; init; } = default!;
        public string Email { get; init; } = default!;
        public IReadOnlyList<string> Permissions { get; init; } = [];
        public DateTime ExpiresAt { get; init; }
    }
}
