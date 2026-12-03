using System.ComponentModel.DataAnnotations;

namespace AuthService.Models;

public sealed class UserRecord
{
    public int UserId { get; init; }
    public string Email { get; init; } = string.Empty;
    public string PasswordHash { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string Role { get; init; } = "User";
    public long StorageQuotaBytes { get; init; }
    public long UsedStorageBytes { get; init; }
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
}

public sealed class RefreshTokenRecord
{
    public int TokenId { get; init; }
    public int UserId { get; init; }
    public string TokenHash { get; init; } = string.Empty;
    public DateTime ExpiresAt { get; init; }
    public DateTime? RevokedAt { get; init; }
}

public sealed class RegisterRequest
{
    [Required, EmailAddress, MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(128)]
    public string Password { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;
}

public sealed class LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public sealed class RefreshRequest
{
    public string? RefreshToken { get; set; }
}

public sealed class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(128)]
    public string NewPassword { get; set; } = string.Empty;
}

public sealed class AdminCreateUserRequest
{
    [Required, EmailAddress, MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(128)]
    public string Password { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = "User";

    public long? StorageQuotaBytes { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class AdminUpdateUserRequest
{
    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = "User";

    [Range(1, long.MaxValue)]
    public long StorageQuotaBytes { get; set; }

    public bool IsActive { get; set; }
}

public sealed class UserProfileDto
{
    public int UserId { get; init; }
    public string Email { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public long StorageQuotaBytes { get; init; }
    public long UsedStorageBytes { get; init; }
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }

    public static UserProfileDto FromRecord(UserRecord u) => new()
    {
        UserId = u.UserId,
        Email = u.Email,
        FirstName = u.FirstName,
        LastName = u.LastName,
        Role = u.Role,
        StorageQuotaBytes = u.StorageQuotaBytes,
        UsedStorageBytes = u.UsedStorageBytes,
        IsActive = u.IsActive,
        CreatedAt = u.CreatedAt
    };
}

public sealed class AuthResponse
{
    public string AccessToken { get; init; } = string.Empty;
    public int ExpiresInSeconds { get; init; }
    public UserProfileDto User { get; init; } = new();
}
