using AuthService.Data;
using AuthService.Models;
using AuthService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace AuthService.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private const string RefreshCookieName = "bom_refresh_token";

    private readonly IUserRepository _users;
    private readonly JwtTokenService _jwt;
    private readonly long _defaultQuotaBytes;
    private readonly bool _cookieSecure;

    public AuthController(
        IUserRepository users,
        JwtTokenService jwt,
        IConfiguration configuration)
    {
        _users = users;
        _jwt = jwt;
        _defaultQuotaBytes = long.Parse(configuration["ModelStorage:QuotaBytes"] ?? "1073741824");
        _cookieSecure = bool.Parse(configuration["Jwt:CookieSecure"] ?? "false");
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request)
    {
        string normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await _users.GetByEmailAsync(normalizedEmail) is not null)
        {
            return Conflict(new { message = "An account with this email already exists." });
        }

        string passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: 11);

        int userId;
        try
        {
            userId = await _users.CreateUserAsync(
                normalizedEmail,
                passwordHash,
                request.FirstName,
                request.LastName,
                "User",
                _defaultQuotaBytes,
                isActive: true);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return Conflict(new { message = "An account with this email already exists." });
        }

        UserRecord createdUser = (await _users.GetByIdAsync(userId))!;
        AuthResponse response = await IssueTokensAsync(createdUser);
        return CreatedAtAction(nameof(Me), response);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request)
    {
        UserRecord? user = await _users.GetByEmailAsync(request.Email);
        if (user is null || !user.IsActive || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return Unauthorized(new { message = "Invalid email or password." });
        }

        AuthResponse response = await IssueTokensAsync(user);
        return Ok(response);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh([FromBody] RefreshRequest? body = null)
    {
        string? rawToken = Request.Cookies[RefreshCookieName];
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            rawToken = body?.RefreshToken;
        }

        if (string.IsNullOrWhiteSpace(rawToken))
        {
            return Unauthorized(new { message = "Refresh token is missing." });
        }

        string tokenHash = JwtTokenService.HashRefreshToken(rawToken);
        RefreshTokenRecord? stored = await _users.GetActiveRefreshTokenAsync(tokenHash);
        if (stored is null)
        {
            ClearRefreshCookie();
            return Unauthorized(new { message = "Refresh token is invalid or expired." });
        }

        UserRecord? user = await _users.GetByIdAsync(stored.UserId);
        if (user is null || !user.IsActive)
        {
            await _users.RevokeRefreshTokenAsync(stored.TokenId);
            ClearRefreshCookie();
            return Unauthorized(new { message = "Account is inactive or unavailable." });
        }

        // Rotate refresh token on every use
        await _users.RevokeRefreshTokenAsync(stored.TokenId);
        AuthResponse response = await IssueTokensAsync(user);
        return Ok(response);
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        string? rawToken = Request.Cookies[RefreshCookieName];
        if (!string.IsNullOrWhiteSpace(rawToken))
        {
            string tokenHash = JwtTokenService.HashRefreshToken(rawToken);
            await _users.RevokeRefreshTokenByHashAsync(tokenHash);
        }

        ClearRefreshCookie();
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserProfileDto>> Me()
    {
        if (!TryGetCurrentUserId(out int userId))
        {
            return Unauthorized();
        }

        UserRecord? user = await _users.GetByIdAsync(userId);
        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        return Ok(UserProfileDto.FromRecord(user));
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        if (!TryGetCurrentUserId(out int userId))
        {
            return Unauthorized();
        }

        UserRecord? user = await _users.GetByIdAsync(userId);
        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
        {
            return BadRequest(new { message = "Current password is incorrect." });
        }

        string newHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword, workFactor: 11);
        await _users.UpdatePasswordHashAsync(userId, newHash);
        await _users.RevokeAllUserRefreshTokensAsync(userId);
        ClearRefreshCookie();

        return NoContent();
    }

    private async Task<AuthResponse> IssueTokensAsync(UserRecord user)
    {
        string accessToken = _jwt.GenerateAccessToken(user);
        string rawRefreshToken = JwtTokenService.GenerateRefreshToken();
        string refreshHash = JwtTokenService.HashRefreshToken(rawRefreshToken);
        DateTime expiresAt = _jwt.RefreshTokenExpiresAtUtc;

        await _users.StoreRefreshTokenAsync(user.UserId, refreshHash, expiresAt);

        Response.Cookies.Append(RefreshCookieName, rawRefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = _cookieSecure,
            SameSite = SameSiteMode.Strict,
            Path = "/api/auth",
            Expires = expiresAt
        });

        return new AuthResponse
        {
            AccessToken = accessToken,
            ExpiresInSeconds = _jwt.AccessTokenExpiresInSeconds,
            User = UserProfileDto.FromRecord(user)
        };
    }

    private void ClearRefreshCookie()
    {
        Response.Cookies.Delete(RefreshCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = _cookieSecure,
            SameSite = SameSiteMode.Strict,
            Path = "/api/auth"
        });
    }

    private bool TryGetCurrentUserId(out int userId)
    {
        string? sub = User.FindFirst("sub")?.Value;
        return int.TryParse(sub, out userId);
    }
}
