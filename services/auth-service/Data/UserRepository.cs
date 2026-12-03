using AuthService.Models;
using Microsoft.Data.SqlClient;

namespace AuthService.Data;

public sealed class UserRepository : IUserRepository
{
    private readonly string _connectionString;

    public UserRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Missing DefaultConnection string.");
    }

    private static UserRecord MapUser(SqlDataReader reader) => new()
    {
        UserId = reader.GetInt32(reader.GetOrdinal("USER_ID")),
        Email = reader.GetString(reader.GetOrdinal("EMAIL")),
        PasswordHash = reader.GetString(reader.GetOrdinal("PASSWORD_HASH")),
        FirstName = reader.GetString(reader.GetOrdinal("FIRST_NAME")),
        LastName = reader.GetString(reader.GetOrdinal("LAST_NAME")),
        Role = reader.GetString(reader.GetOrdinal("ROLE")),
        StorageQuotaBytes = reader.GetInt64(reader.GetOrdinal("STORAGE_QUOTA_BYTES")),
        UsedStorageBytes = reader.GetInt64(reader.GetOrdinal("USED_STORAGE_BYTES")),
        IsActive = reader.GetBoolean(reader.GetOrdinal("IS_ACTIVE")),
        CreatedAt = reader.GetDateTime(reader.GetOrdinal("CREATED_AT"))
    };

    private const string UserSelectColumns = @"
        SELECT
            u.USER_ID,
            u.EMAIL,
            u.PASSWORD_HASH,
            u.FIRST_NAME,
            u.LAST_NAME,
            u.ROLE,
            u.STORAGE_QUOTA_BYTES,
            ISNULL((SELECT SUM(m.FILE_SIZE_BYTES) FROM dbo.MODELS_3D m WHERE m.OWNER_USER_ID = u.USER_ID), 0) AS USED_STORAGE_BYTES,
            u.IS_ACTIVE,
            u.CREATED_AT
        FROM dbo.USERS u";

    public async Task<UserRecord?> GetByEmailAsync(string email)
    {
        const string sql = UserSelectColumns + " WHERE u.EMAIL = @Email";
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Email", email.Trim().ToLowerInvariant());

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapUser(reader) : null;
    }

    public async Task<UserRecord?> GetByIdAsync(int userId)
    {
        const string sql = UserSelectColumns + " WHERE u.USER_ID = @UserId";
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@UserId", userId);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapUser(reader) : null;
    }

    public async Task<IReadOnlyList<UserRecord>> GetAllAsync()
    {
        const string sql = UserSelectColumns + " ORDER BY u.USER_ID ASC";
        var users = new List<UserRecord>();

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            users.Add(MapUser(reader));
        }

        return users;
    }

    public async Task<int> CreateUserAsync(
        string email,
        string passwordHash,
        string firstName,
        string lastName,
        string role,
        long storageQuotaBytes,
        bool isActive)
    {
        const string sql = @"
            INSERT INTO dbo.USERS (EMAIL, PASSWORD_HASH, FIRST_NAME, LAST_NAME, ROLE, STORAGE_QUOTA_BYTES, IS_ACTIVE)
            OUTPUT INSERTED.USER_ID
            VALUES (@Email, @PasswordHash, @FirstName, @LastName, @Role, @Quota, @IsActive)";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Email", email.Trim().ToLowerInvariant());
        cmd.Parameters.AddWithValue("@PasswordHash", passwordHash);
        cmd.Parameters.AddWithValue("@FirstName", firstName.Trim());
        cmd.Parameters.AddWithValue("@LastName", lastName.Trim());
        cmd.Parameters.AddWithValue("@Role", role);
        cmd.Parameters.AddWithValue("@Quota", storageQuotaBytes);
        cmd.Parameters.AddWithValue("@IsActive", isActive);

        await conn.OpenAsync();
        object? result = await cmd.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    public async Task<bool> UpdateUserAsync(
        int userId,
        string firstName,
        string lastName,
        string role,
        long storageQuotaBytes,
        bool isActive)
    {
        const string sql = @"
            UPDATE dbo.USERS
            SET FIRST_NAME = @FirstName,
                LAST_NAME = @LastName,
                ROLE = @Role,
                STORAGE_QUOTA_BYTES = @Quota,
                IS_ACTIVE = @IsActive
            WHERE USER_ID = @UserId";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@UserId", userId);
        cmd.Parameters.AddWithValue("@FirstName", firstName.Trim());
        cmd.Parameters.AddWithValue("@LastName", lastName.Trim());
        cmd.Parameters.AddWithValue("@Role", role);
        cmd.Parameters.AddWithValue("@Quota", storageQuotaBytes);
        cmd.Parameters.AddWithValue("@IsActive", isActive);

        await conn.OpenAsync();
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task UpdatePasswordHashAsync(int userId, string newPasswordHash)
    {
        const string sql = "UPDATE dbo.USERS SET PASSWORD_HASH = @Hash WHERE USER_ID = @UserId";
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@UserId", userId);
        cmd.Parameters.AddWithValue("@Hash", newPasswordHash);

        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<bool> DeleteUserAsync(int userId)
    {
        const string sql = "DELETE FROM dbo.USERS WHERE USER_ID = @UserId";
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@UserId", userId);

        await conn.OpenAsync();
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> HasOwnedModelsAsync(int userId)
    {
        const string sql = "SELECT COUNT(1) FROM dbo.MODELS_3D WHERE OWNER_USER_ID = @UserId";
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@UserId", userId);

        await conn.OpenAsync();
        int count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        return count > 0;
    }

    public async Task StoreRefreshTokenAsync(int userId, string tokenHash, DateTime expiresAtUtc)
    {
        const string sql = @"
            INSERT INTO dbo.REFRESH_TOKENS (USER_ID, TOKEN_HASH, EXPIRES_AT)
            VALUES (@UserId, @TokenHash, @ExpiresAt)";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@UserId", userId);
        cmd.Parameters.AddWithValue("@TokenHash", tokenHash);
        cmd.Parameters.AddWithValue("@ExpiresAt", expiresAtUtc);

        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<RefreshTokenRecord?> GetActiveRefreshTokenAsync(string tokenHash)
    {
        const string sql = @"
            SELECT TOP 1 TOKEN_ID, USER_ID, TOKEN_HASH, EXPIRES_AT, REVOKED_AT
            FROM dbo.REFRESH_TOKENS
            WHERE TOKEN_HASH = @TokenHash
              AND REVOKED_AT IS NULL
              AND EXPIRES_AT > SYSUTCDATETIME()";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@TokenHash", tokenHash);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;

        return new RefreshTokenRecord
        {
            TokenId = reader.GetInt32(reader.GetOrdinal("TOKEN_ID")),
            UserId = reader.GetInt32(reader.GetOrdinal("USER_ID")),
            TokenHash = reader.GetString(reader.GetOrdinal("TOKEN_HASH")),
            ExpiresAt = reader.GetDateTime(reader.GetOrdinal("EXPIRES_AT")),
            RevokedAt = reader.IsDBNull(reader.GetOrdinal("REVOKED_AT"))
                ? null
                : reader.GetDateTime(reader.GetOrdinal("REVOKED_AT"))
        };
    }

    public async Task RevokeRefreshTokenAsync(int tokenId)
    {
        const string sql = "UPDATE dbo.REFRESH_TOKENS SET REVOKED_AT = SYSUTCDATETIME() WHERE TOKEN_ID = @TokenId";
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@TokenId", tokenId);

        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task RevokeRefreshTokenByHashAsync(string tokenHash)
    {
        const string sql = @"
            UPDATE dbo.REFRESH_TOKENS
            SET REVOKED_AT = SYSUTCDATETIME()
            WHERE TOKEN_HASH = @TokenHash AND REVOKED_AT IS NULL";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@TokenHash", tokenHash);

        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task RevokeAllUserRefreshTokensAsync(int userId)
    {
        const string sql = @"
            UPDATE dbo.REFRESH_TOKENS
            SET REVOKED_AT = SYSUTCDATETIME()
            WHERE USER_ID = @UserId AND REVOKED_AT IS NULL";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@UserId", userId);

        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }
}
