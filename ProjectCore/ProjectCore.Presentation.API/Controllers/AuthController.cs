using System.Collections.Concurrent;
using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectCore.Application.Logging;
using ProjectCore.Application.UseCases.Users.Commands.Login;
using ProjectCore.Presentation.API.Authentication;
using ProjectCore.Presentation.API.Models.Requests;
using ProjectCore.Presentation.API.Models.Responses;
using ProjectCore.Infrastructure.Persistence;
using ProjectCore.Domain.Enums;

namespace ProjectCore.Presentation.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ILogger<AuthController> _logger;
    private readonly ApplicationDbContext _master;
    private readonly TenantDatabaseRouter _router;

    // In-memory refresh token store.
    // TODO: replace with a persistent store (DB / Redis) before production
    //       to survive restarts and support horizontal scaling.
    private static readonly ConcurrentDictionary<string, RefreshTokenEntry> _refreshTokens = new();

    public AuthController(IMediator mediator, IJwtTokenService jwtTokenService, ILogger<AuthController> logger,
        ApplicationDbContext master, TenantDatabaseRouter router)
    {
        _mediator = mediator;
        _jwtTokenService = jwtTokenService;
        _logger = logger;
        _master = master;
        _router = router;
    }

    /// <summary>Login and receive JWT access + refresh tokens.</summary>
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

        var isSystemAdmin = result.IsSystemAdmin;
        var memberships = _router.ActiveMemberships(result.UserId);
        if (request.TenantId is null && !isSystemAdmin)
        {
            var options = await (from candidate in memberships
                                 join tenant in _master.Tenants on candidate.TenantId equals tenant.Id
                                 orderby tenant.Name
                                 select new LoginTenantOption(tenant.Id, tenant.Name)).ToListAsync(cancellationToken);
            if (options.Count == 0)
                return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("No active tenant membership"));
            if (options.Count > 1)
                return Conflict(ApiResponse<IReadOnlyList<LoginTenantOption>>.Ok(options, "Select a tenant"));
            request.TenantId = options[0].Id;
        }

        var membership = request.TenantId.HasValue
            ? await memberships.SingleOrDefaultAsync(x => x.TenantId == request.TenantId, cancellationToken)
            : null;
        if (request.TenantId.HasValue && membership is null)
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("Invalid tenant membership"));

        var permissions = membership is null
            ? await ReadHostPermissionsAsync(cancellationToken)
            : await _router.GetPermissionsAsync(membership, cancellationToken);
        var sessionId = Guid.NewGuid();
        var hostContext = isSystemAdmin && membership is null;
        var tenantAdmin = membership?.IsTenantAdmin == true;
        var accessToken = _jwtTokenService.GenerateAccessToken(
            result.UserId, result.UserName, result.Email, permissions, sessionId, request.TenantId, hostContext, tenantAdmin);
        var refreshToken = _jwtTokenService.GenerateRefreshToken();

        _refreshTokens[refreshToken] = new RefreshTokenEntry
        {
            UserId      = result.UserId,
            UserName    = result.UserName,
            Email       = result.Email,
            TenantId = request.TenantId,
            SessionId = sessionId,
            ExpiresAt   = DateTime.UtcNow.AddDays(7),
        };

        _logger.LogInformation(LogEvents.AuthLoginSuccess,
            "Token issued. UserId={UserId} UserName={UserName}",
            result.UserId, result.UserName);

        return Ok(ApiResponse<LoginResponse>.Ok(new LoginResponse
        {
            AccessToken  = accessToken,
            RefreshToken = refreshToken,
            User = new AuthUserInfo
            {
                Id          = result.UserId,
                UserName    = result.UserName,
                Email       = result.Email,
                Permissions = permissions,
                TenantId = request.TenantId,
                IsSystemAdmin = hostContext,
                IsTenantAdmin = tenantAdmin,
            },
        }, "Login successful"));
    }

    /// <summary>Exchange an expired access token + valid refresh token for new tokens.</summary>
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var principal = _jwtTokenService.ValidateExpiredToken(request.AccessToken);
        if (principal is null)
        {
            _logger.LogWarning(LogEvents.AuthViolation,
                "Token refresh rejected — invalid access token.");
            return Unauthorized(ApiResponse.Fail("Invalid access token"));
        }

        if (!_refreshTokens.TryGetValue(request.RefreshToken, out var entry) ||
            entry.ExpiresAt < DateTime.UtcNow ||
            principal.FindFirstValue("session_id") != entry.SessionId.ToString() ||
            principal.FindFirstValue(ClaimTypes.NameIdentifier) != entry.UserId.ToString())
        {
            _logger.LogWarning(LogEvents.AuthViolation,
                "Token refresh rejected — invalid or expired refresh token. UserId={UserId}",
                principal.FindFirstValue(ClaimTypes.NameIdentifier));
            return Unauthorized(ApiResponse.Fail("Invalid or expired refresh token"));
        }

        var user = await _master.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == entry.UserId, cancellationToken);
        var membership = entry.TenantId.HasValue
            ? await _router.ActiveMemberships(entry.UserId).SingleOrDefaultAsync(x => x.TenantId == entry.TenantId, cancellationToken)
            : null;
        if (user is null || (entry.TenantId.HasValue ? membership is null : !user.IsSystemAdmin))
            return Unauthorized(ApiResponse.Fail("Session scope is no longer available"));

        var permissions = membership is null
            ? await ReadHostPermissionsAsync(cancellationToken)
            : await _router.GetPermissionsAsync(membership, cancellationToken);
        if (!_refreshTokens.TryRemove(request.RefreshToken, out _))
            return Unauthorized(ApiResponse.Fail("Refresh token already used"));

        var newAccessToken  = _jwtTokenService.GenerateAccessToken(
            user.Id, user.UserName.Value, user.Email.Value, permissions, entry.SessionId, entry.TenantId,
            membership is null && user.IsSystemAdmin, membership?.IsTenantAdmin == true);
        var newRefreshToken = _jwtTokenService.GenerateRefreshToken();

        _refreshTokens[newRefreshToken] = entry with { ExpiresAt = DateTime.UtcNow.AddDays(7) };

        _logger.LogInformation(LogEvents.AuthTokenRefreshed,
            "Token refreshed. UserId={UserId} UserName={UserName}",
            entry.UserId, entry.UserName);

        return Ok(ApiResponse<RefreshTokenResponse>.Ok(new RefreshTokenResponse
        {
            AccessToken  = newAccessToken,
            RefreshToken = newRefreshToken,
        }, "Token refreshed"));
    }

    /// <summary>Return current user info decoded from the access token claims.</summary>
    [HttpGet("me")]
    [Authorize]
    public IActionResult Me()
    {
        return Ok(ApiResponse<AuthUserInfo>.Ok(new AuthUserInfo
        {
            Id          = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
            UserName    = User.FindFirstValue(ClaimTypes.Name)!,
            Email       = User.FindFirstValue(ClaimTypes.Email)!,
            Permissions = User.FindAll("permission").Select(c => c.Value).ToList(),
            TenantId = Guid.TryParse(User.FindFirstValue("tenant_id"), out var tenantId) ? tenantId : null,
            IsSystemAdmin = User.HasClaim("is_system_admin", "true"),
            IsTenantAdmin = User.HasClaim("is_tenant_admin", "true"),
        }));
    }

    /// <summary>Logout — invalidate the provided refresh token.</summary>
    [HttpPost("logout")]
    [Authorize]
    public IActionResult Logout([FromBody] LogoutRequest? request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (request?.RefreshToken is not null &&
            _refreshTokens.TryGetValue(request.RefreshToken, out var entry) &&
            entry.SessionId.ToString() == User.FindFirstValue("session_id"))
            _refreshTokens.TryRemove(request.RefreshToken, out _);

        _logger.LogInformation(LogEvents.AuthLogout,
            "User logged out. UserId={UserId}", userId);

        return Ok(ApiResponse.Ok("Logged out successfully"));
    }

    private Task<List<string>> ReadHostPermissionsAsync(CancellationToken cancellationToken) =>
        _master.Permissions.AsNoTracking().Where(x => x.Status == EntityStatus.Active)
            .Select(x => x.Code.Value).Distinct().ToListAsync(cancellationToken);

    private sealed record RefreshTokenEntry
    {
        public Guid UserId { get; init; }
        public string UserName { get; init; } = default!;
        public string Email { get; init; } = default!;
        public Guid? TenantId { get; init; }
        public Guid SessionId { get; init; }
        public DateTime ExpiresAt { get; init; }
    }
}
