using System.IdentityModel.Tokens.Jwt;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using AuthService.Controllers;
using AuthService.Data;
using AuthService.Models;
using AuthService.Services;
using BomCalculatorService.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using ModelStorageService.Controllers;

namespace AuthService.Tests;

public class JwtAndSecurityTests
{
    private static string CreateRandomSecret() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    private static IConfiguration CreateAuthConfig(string jwtSecret) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Secret"] = jwtSecret,
                ["Jwt:Issuer"] = "BomAuthService",
                ["Jwt:Audience"] = "BomClients",
                ["Jwt:AccessTokenMinutes"] = "15",
                ["Jwt:RefreshTokenDays"] = "7",
                ["Jwt:CookieSecure"] = "false",
                ["ModelStorage:QuotaBytes"] = "1073741824"
            })
            .Build();

    [Fact]
    public void BCrypt_HashAndVerify_WorksAndUsesUniqueSalts()
    {
        string rawPassword = $"Pass-{Guid.NewGuid():N}!";
        string hash1 = BCrypt.Net.BCrypt.HashPassword(rawPassword, workFactor: 10);
        string hash2 = BCrypt.Net.BCrypt.HashPassword(rawPassword, workFactor: 10);

        Assert.NotEqual(hash1, hash2);
        Assert.True(BCrypt.Net.BCrypt.Verify(rawPassword, hash1));
        Assert.True(BCrypt.Net.BCrypt.Verify(rawPassword, hash2));
        Assert.False(BCrypt.Net.BCrypt.Verify(rawPassword + "x", hash1));
    }

    [Fact]
    public void JwtTokenService_GenerateAccessToken_ProducesValidSignedJwtWithExpectedClaims()
    {
        string secret = CreateRandomSecret();
        var service = new JwtTokenService(CreateAuthConfig(secret));
        var user = new UserRecord
        {
            UserId = 7,
            Email = "engineer@bom.local",
            FirstName = "Ada",
            LastName = "Lovelace",
            Role = "Administrator",
            StorageQuotaBytes = 1_073_741_824L,
            IsActive = true
        };

        string token = service.GenerateAccessToken(user);

        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var validationParams = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "BomAuthService",
            ValidateAudience = true,
            ValidAudience = "BomClients",
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
            NameClaimType = "sub",
            RoleClaimType = "role"
        };

        var principal = handler.ValidateToken(token, validationParams, out SecurityToken validated);
        Assert.IsType<JwtSecurityToken>(validated);
        Assert.Equal("7", principal.FindFirst("sub")?.Value);
        Assert.Equal("engineer@bom.local", principal.FindFirst("email")?.Value);
        Assert.Equal("Administrator", principal.FindFirst("role")?.Value);
        Assert.True(principal.IsInRole("Administrator"));

        // Tampered signing key must be rejected
        var wrongParams = validationParams.Clone();
        wrongParams.IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(CreateRandomSecret()));
        Assert.ThrowsAny<SecurityTokenException>(() => handler.ValidateToken(token, wrongParams, out _));
    }

    [Fact]
    public void RefreshToken_GenerationAndHashing_IsUrlSafeAndDeterministic()
    {
        string raw1 = JwtTokenService.GenerateRefreshToken();
        string raw2 = JwtTokenService.GenerateRefreshToken();

        Assert.NotEqual(raw1, raw2);
        Assert.DoesNotContain("+", raw1);
        Assert.DoesNotContain("/", raw1);
        Assert.DoesNotContain("=", raw1);

        string hashA = JwtTokenService.HashRefreshToken(raw1);
        string hashB = JwtTokenService.HashRefreshToken(raw1);
        Assert.Equal(hashA, hashB);
        Assert.Equal(64, hashA.Length);
    }

    [Fact]
    public async Task AuthController_LoginAndRefresh_RotatesRefreshToken()
    {
        string secret = CreateRandomSecret();
        string rawPassword = $"Pw-{Guid.NewGuid():N}!";
        var config = CreateAuthConfig(secret);
        var jwtService = new JwtTokenService(config);

        var repo = new FakeUserRepository();
        repo.SeedUser(new UserRecord
        {
            UserId = 1,
            Email = "user@bom.local",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(rawPassword, workFactor: 10),
            FirstName = "Test",
            LastName = "User",
            Role = "User",
            StorageQuotaBytes = 1_073_741_824L,
            IsActive = true
        });

        var controller = new AuthController(repo, jwtService, config)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

        // Login succeeds with valid credentials
        var loginResult = await controller.Login(new LoginRequest
        {
            Email = "user@bom.local",
            Password = rawPassword
        });
        var okLogin = Assert.IsType<OkObjectResult>(loginResult.Result);
        var authResp = Assert.IsType<AuthResponse>(okLogin.Value);
        Assert.False(string.IsNullOrWhiteSpace(authResp.AccessToken));
        Assert.Single(repo.StoredTokens);

        string firstTokenHash = repo.StoredTokens[0].TokenHash;
        string? setCookie = controller.Response.Headers.SetCookie.ToString();
        Assert.Contains("bom_refresh_token=", setCookie);

        // Extract raw refresh token from Set-Cookie header to simulate browser cookie round-trip
        string cookieValue = setCookie.Split("bom_refresh_token=")[1].Split(';')[0];

        var refreshController = new AuthController(repo, jwtService, config)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
        refreshController.Request.Headers.Cookie = $"bom_refresh_token={cookieValue}";

        var refreshResult = await refreshController.Refresh();
        var okRefresh = Assert.IsType<OkObjectResult>(refreshResult.Result);
        var refreshedAuth = Assert.IsType<AuthResponse>(okRefresh.Value);
        Assert.False(string.IsNullOrWhiteSpace(refreshedAuth.AccessToken));

        // Previous token is revoked and a new one is stored
        Assert.NotNull(repo.StoredTokens[0].RevokedAt);
        Assert.Equal(2, repo.StoredTokens.Count);
        Assert.NotEqual(firstTokenHash, repo.StoredTokens[1].TokenHash);
    }

    [Fact]
    public async Task AuthController_LoginWithWrongPassword_ReturnsUnauthorized()
    {
        string secret = CreateRandomSecret();
        var config = CreateAuthConfig(secret);
        var repo = new FakeUserRepository();
        repo.SeedUser(new UserRecord
        {
            UserId = 1,
            Email = "user@bom.local",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword($"Pw-{Guid.NewGuid():N}!", workFactor: 10),
            Role = "User",
            IsActive = true
        });

        var controller = new AuthController(repo, new JwtTokenService(config), config)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        var result = await controller.Login(new LoginRequest
        {
            Email = "user@bom.local",
            Password = "wrong-password"
        });

        Assert.IsType<UnauthorizedObjectResult>(result.Result);
    }

    [Fact]
    public void Controllers_EnforceExpectedRbacAttributes()
    {
        var usersAuth = typeof(UsersController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(usersAuth);
        Assert.Equal("Administrator", usersAuth!.Roles);

        var modelsAuth = typeof(ModelsController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(modelsAuth);

        var bomAuth = typeof(BomController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(bomAuth);
    }

    private sealed class FakeUserRepository : IUserRepository
    {
        private readonly List<UserRecord> _users = [];
        public List<RefreshTokenRecord> StoredTokens { get; } = [];

        public void SeedUser(UserRecord user) => _users.Add(user);

        public Task<UserRecord?> GetByEmailAsync(string email)
            => Task.FromResult(_users.FirstOrDefault(u => u.Email == email.Trim().ToLowerInvariant()));

        public Task<UserRecord?> GetByIdAsync(int userId)
            => Task.FromResult(_users.FirstOrDefault(u => u.UserId == userId));

        public Task<IReadOnlyList<UserRecord>> GetAllAsync()
            => Task.FromResult<IReadOnlyList<UserRecord>>(_users);

        public Task<int> CreateUserAsync(string email, string passwordHash, string firstName, string lastName, string role, long storageQuotaBytes, bool isActive)
            => Task.FromResult(_users.Count + 1);

        public Task<bool> UpdateUserAsync(int userId, string firstName, string lastName, string role, long storageQuotaBytes, bool isActive)
            => Task.FromResult(true);

        public Task UpdatePasswordHashAsync(int userId, string newPasswordHash)
            => Task.CompletedTask;

        public Task<bool> DeleteUserAsync(int userId)
            => Task.FromResult(true);

        public Task<bool> HasOwnedModelsAsync(int userId)
            => Task.FromResult(false);

        public Task StoreRefreshTokenAsync(int userId, string tokenHash, DateTime expiresAtUtc)
        {
            StoredTokens.Add(new RefreshTokenRecord
            {
                TokenId = StoredTokens.Count + 1,
                UserId = userId,
                TokenHash = tokenHash,
                ExpiresAt = expiresAtUtc
            });
            return Task.CompletedTask;
        }

        public Task<RefreshTokenRecord?> GetActiveRefreshTokenAsync(string tokenHash)
            => Task.FromResult(StoredTokens.FirstOrDefault(t =>
                t.TokenHash == tokenHash && t.RevokedAt is null && t.ExpiresAt > DateTime.UtcNow));

        public Task RevokeRefreshTokenAsync(int tokenId)
        {
            int idx = StoredTokens.FindIndex(t => t.TokenId == tokenId);
            if (idx >= 0)
            {
                var t = StoredTokens[idx];
                StoredTokens[idx] = new RefreshTokenRecord
                {
                    TokenId = t.TokenId,
                    UserId = t.UserId,
                    TokenHash = t.TokenHash,
                    ExpiresAt = t.ExpiresAt,
                    RevokedAt = DateTime.UtcNow
                };
            }
            return Task.CompletedTask;
        }

        public Task RevokeRefreshTokenByHashAsync(string tokenHash)
        {
            int idx = StoredTokens.FindIndex(t => t.TokenHash == tokenHash);
            if (idx >= 0)
            {
                var t = StoredTokens[idx];
                StoredTokens[idx] = new RefreshTokenRecord
                {
                    TokenId = t.TokenId,
                    UserId = t.UserId,
                    TokenHash = t.TokenHash,
                    ExpiresAt = t.ExpiresAt,
                    RevokedAt = DateTime.UtcNow
                };
            }
            return Task.CompletedTask;
        }

        public Task RevokeAllUserRefreshTokensAsync(int userId)
        {
            for (int i = 0; i < StoredTokens.Count; i++)
            {
                if (StoredTokens[i].UserId == userId)
                {
                    var t = StoredTokens[i];
                    StoredTokens[i] = new RefreshTokenRecord
                    {
                        TokenId = t.TokenId,
                        UserId = t.UserId,
                        TokenHash = t.TokenHash,
                        ExpiresAt = t.ExpiresAt,
                        RevokedAt = DateTime.UtcNow
                    };
                }
            }
            return Task.CompletedTask;
        }
    }
}
