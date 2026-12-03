using AuthService.Models;

namespace AuthService.Data;

public interface IUserRepository
{
    Task<UserRecord?> GetByEmailAsync(string email);
    Task<UserRecord?> GetByIdAsync(int userId);
    Task<IReadOnlyList<UserRecord>> GetAllAsync();
    Task<int> CreateUserAsync(
        string email,
        string passwordHash,
        string firstName,
        string lastName,
        string role,
        long storageQuotaBytes,
        bool isActive);
    Task<bool> UpdateUserAsync(
        int userId,
        string firstName,
        string lastName,
        string role,
        long storageQuotaBytes,
        bool isActive);
    Task UpdatePasswordHashAsync(int userId, string newPasswordHash);
    Task<bool> DeleteUserAsync(int userId);
    Task<bool> HasOwnedModelsAsync(int userId);
    Task StoreRefreshTokenAsync(int userId, string tokenHash, DateTime expiresAtUtc);
    Task<RefreshTokenRecord?> GetActiveRefreshTokenAsync(string tokenHash);
    Task RevokeRefreshTokenAsync(int tokenId);
    Task RevokeRefreshTokenByHashAsync(string tokenHash);
    Task RevokeAllUserRefreshTokensAsync(int userId);
}
