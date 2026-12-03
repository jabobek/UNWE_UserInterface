using Microsoft.Data.SqlClient;
using ModelStorageService.Models;

namespace ModelStorageService.Data;

public sealed class ModelRepository : IModelRepository
{
    private readonly string _connectionString;
    private readonly long _defaultQuotaBytes;

    public ModelRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Missing DefaultConnection string.");
        _defaultQuotaBytes = long.Parse(configuration["ModelStorage:QuotaBytes"] ?? "1073741824");
    }

    public async Task<QuotaStatusDto> GetQuotaAsync(int userId)
    {
        const string sql = @"
            SELECT
                ISNULL(u.STORAGE_QUOTA_BYTES, @DefaultQuota) AS QUOTA_BYTES,
                ISNULL(SUM(m.FILE_SIZE_BYTES), 0) AS USED_BYTES,
                COUNT(m.MODEL_ID) AS OWNED_COUNT
            FROM dbo.USERS u
            LEFT JOIN dbo.MODELS_3D m ON m.OWNER_USER_ID = u.USER_ID
            WHERE u.USER_ID = @UserId
            GROUP BY u.STORAGE_QUOTA_BYTES";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@UserId", userId);
        cmd.Parameters.AddWithValue("@DefaultQuota", _defaultQuotaBytes);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return new QuotaStatusDto
            {
                QuotaBytes = _defaultQuotaBytes,
                UsedBytes = 0,
                RemainingBytes = _defaultQuotaBytes,
                OwnedModelCount = 0
            };
        }

        long quota = reader.GetInt64(reader.GetOrdinal("QUOTA_BYTES"));
        long used = reader.GetInt64(reader.GetOrdinal("USED_BYTES"));
        int count = reader.GetInt32(reader.GetOrdinal("OWNED_COUNT"));

        return new QuotaStatusDto
        {
            QuotaBytes = quota,
            UsedBytes = used,
            RemainingBytes = Math.Max(0, quota - used),
            OwnedModelCount = count
        };
    }

    public async Task<IReadOnlyList<Model3dDto>> GetPublicLibraryAsync(
        int currentUserId,
        string? search,
        string? format,
        string? category)
    {
        var sql = @"
            SELECT
                m.MODEL_ID, m.OWNER_USER_ID, u.EMAIL AS OWNER_EMAIL,
                m.NAME, m.DESCRIPTION, m.CATEGORY, m.FILE_FORMAT, m.FILE_SIZE_BYTES,
                m.VOLUME_CM3, m.SURFACE_AREA_CM2, m.DIM_X_MM, m.DIM_Y_MM, m.DIM_Z_MM,
                m.TRIANGLE_COUNT, m.IS_PUBLIC, m.DEFAULT_MATERIAL_ID, m.LINKED_PRODUCT_ID,
                m.CREATED_AT,
                uml.CUSTOM_NOTE,
                uml.ADDED_AT
            FROM dbo.MODELS_3D m
            INNER JOIN dbo.USERS u ON u.USER_ID = m.OWNER_USER_ID
            LEFT JOIN dbo.USER_MODEL_LIST uml ON uml.MODEL_ID = m.MODEL_ID AND uml.USER_ID = @CurrentUserId
            WHERE m.IS_PUBLIC = 1";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand();
        cmd.Connection = conn;
        cmd.Parameters.AddWithValue("@CurrentUserId", currentUserId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            sql += " AND (m.NAME LIKE @Search OR m.DESCRIPTION LIKE @Search)";
            cmd.Parameters.AddWithValue("@Search", $"%{search.Trim()}%");
        }

        if (!string.IsNullOrWhiteSpace(format))
        {
            sql += " AND m.FILE_FORMAT = @Format";
            cmd.Parameters.AddWithValue("@Format", format.Trim().ToUpperInvariant());
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            sql += " AND m.CATEGORY = @Category";
            cmd.Parameters.AddWithValue("@Category", category.Trim());
        }

        sql += " ORDER BY m.CREATED_AT DESC";
        cmd.CommandText = sql;

        var items = new List<Model3dDto>();
        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(MapModelDto(reader, currentUserId));
        }

        return items;
    }

    public async Task<IReadOnlyList<Model3dDto>> GetMyModelsAsync(int currentUserId)
    {
        const string sql = @"
            SELECT
                m.MODEL_ID, m.OWNER_USER_ID, u.EMAIL AS OWNER_EMAIL,
                m.NAME, m.DESCRIPTION, m.CATEGORY, m.FILE_FORMAT, m.FILE_SIZE_BYTES,
                m.VOLUME_CM3, m.SURFACE_AREA_CM2, m.DIM_X_MM, m.DIM_Y_MM, m.DIM_Z_MM,
                m.TRIANGLE_COUNT, m.IS_PUBLIC, m.DEFAULT_MATERIAL_ID, m.LINKED_PRODUCT_ID,
                m.CREATED_AT,
                uml.CUSTOM_NOTE,
                uml.ADDED_AT
            FROM dbo.MODELS_3D m
            INNER JOIN dbo.USERS u ON u.USER_ID = m.OWNER_USER_ID
            LEFT JOIN dbo.USER_MODEL_LIST uml ON uml.MODEL_ID = m.MODEL_ID AND uml.USER_ID = @CurrentUserId
            WHERE m.OWNER_USER_ID = @CurrentUserId
               OR (uml.USER_ID IS NOT NULL AND m.IS_PUBLIC = 1)
            ORDER BY ISNULL(uml.ADDED_AT, m.CREATED_AT) DESC";

        var items = new List<Model3dDto>();
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@CurrentUserId", currentUserId);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(MapModelDto(reader, currentUserId));
        }

        return items;
    }

    public async Task<Model3dDto?> GetModelByIdAsync(int modelId, int currentUserId)
    {
        const string sql = @"
            SELECT
                m.MODEL_ID, m.OWNER_USER_ID, u.EMAIL AS OWNER_EMAIL,
                m.NAME, m.DESCRIPTION, m.CATEGORY, m.FILE_FORMAT, m.FILE_SIZE_BYTES,
                m.VOLUME_CM3, m.SURFACE_AREA_CM2, m.DIM_X_MM, m.DIM_Y_MM, m.DIM_Z_MM,
                m.TRIANGLE_COUNT, m.IS_PUBLIC, m.DEFAULT_MATERIAL_ID, m.LINKED_PRODUCT_ID,
                m.CREATED_AT,
                uml.CUSTOM_NOTE,
                uml.ADDED_AT
            FROM dbo.MODELS_3D m
            INNER JOIN dbo.USERS u ON u.USER_ID = m.OWNER_USER_ID
            LEFT JOIN dbo.USER_MODEL_LIST uml ON uml.MODEL_ID = m.MODEL_ID AND uml.USER_ID = @CurrentUserId
            WHERE m.MODEL_ID = @ModelId";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@ModelId", modelId);
        cmd.Parameters.AddWithValue("@CurrentUserId", currentUserId);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapModelDto(reader, currentUserId) : null;
    }

    public async Task<ModelStorageRecord?> GetStorageRecordAsync(int modelId)
    {
        const string sql = @"
            SELECT MODEL_ID, OWNER_USER_ID, NAME, FILE_FORMAT, STORAGE_PATH, IS_PUBLIC
            FROM dbo.MODELS_3D
            WHERE MODEL_ID = @ModelId";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@ModelId", modelId);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;

        return new ModelStorageRecord
        {
            ModelId = reader.GetInt32(reader.GetOrdinal("MODEL_ID")),
            OwnerUserId = reader.GetInt32(reader.GetOrdinal("OWNER_USER_ID")),
            Name = reader.GetString(reader.GetOrdinal("NAME")),
            FileFormat = reader.GetString(reader.GetOrdinal("FILE_FORMAT")),
            StoragePath = reader.GetString(reader.GetOrdinal("STORAGE_PATH")),
            IsPublic = reader.GetBoolean(reader.GetOrdinal("IS_PUBLIC"))
        };
    }

    public async Task<int> InsertModelAsync(
        int ownerUserId,
        string name,
        string? description,
        string? category,
        string fileFormat,
        string storagePath,
        long fileSizeBytes,
        GeometryMetrics metrics,
        bool isPublic,
        decimal? defaultMaterialId)
    {
        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        try
        {
            const string insertSql = @"
                INSERT INTO dbo.MODELS_3D (
                    OWNER_USER_ID, NAME, DESCRIPTION, CATEGORY, FILE_FORMAT, STORAGE_PATH,
                    FILE_SIZE_BYTES, VOLUME_CM3, SURFACE_AREA_CM2, DIM_X_MM, DIM_Y_MM, DIM_Z_MM,
                    TRIANGLE_COUNT, IS_PUBLIC, DEFAULT_MATERIAL_ID
                )
                OUTPUT INSERTED.MODEL_ID
                VALUES (
                    @OwnerUserId, @Name, @Description, @Category, @FileFormat, @StoragePath,
                    @FileSizeBytes, @VolumeCm3, @SurfaceAreaCm2, @DimXMm, @DimYMm, @DimZMm,
                    @TriangleCount, @IsPublic, @DefaultMaterialId
                )";

            int modelId;
            await using (var cmd = new SqlCommand(insertSql, conn, (SqlTransaction)tx))
            {
                cmd.Parameters.AddWithValue("@OwnerUserId", ownerUserId);
                cmd.Parameters.AddWithValue("@Name", name.Trim());
                cmd.Parameters.AddWithValue("@Description", (object?)description?.Trim() ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Category", (object?)category?.Trim() ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@FileFormat", fileFormat);
                cmd.Parameters.AddWithValue("@StoragePath", storagePath);
                cmd.Parameters.AddWithValue("@FileSizeBytes", fileSizeBytes);
                cmd.Parameters.AddWithValue("@VolumeCm3", metrics.VolumeCm3);
                cmd.Parameters.AddWithValue("@SurfaceAreaCm2", metrics.SurfaceAreaCm2);
                cmd.Parameters.AddWithValue("@DimXMm", metrics.DimXMm);
                cmd.Parameters.AddWithValue("@DimYMm", metrics.DimYMm);
                cmd.Parameters.AddWithValue("@DimZMm", metrics.DimZMm);
                cmd.Parameters.AddWithValue("@TriangleCount", metrics.TriangleCount);
                cmd.Parameters.AddWithValue("@IsPublic", isPublic);
                cmd.Parameters.AddWithValue("@DefaultMaterialId", (object?)defaultMaterialId ?? DBNull.Value);

                modelId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }

            const string listSql = @"
                INSERT INTO dbo.USER_MODEL_LIST (USER_ID, MODEL_ID)
                VALUES (@UserId, @ModelId)";
            await using (var listCmd = new SqlCommand(listSql, conn, (SqlTransaction)tx))
            {
                listCmd.Parameters.AddWithValue("@UserId", ownerUserId);
                listCmd.Parameters.AddWithValue("@ModelId", modelId);
                await listCmd.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
            return modelId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<bool> UpdateModelAsync(int modelId, int ownerUserId, UpdateModelRequest request)
    {
        const string sql = @"
            UPDATE dbo.MODELS_3D
            SET NAME = @Name,
                DESCRIPTION = @Description,
                CATEGORY = @Category,
                IS_PUBLIC = @IsPublic,
                DEFAULT_MATERIAL_ID = @DefaultMaterialId,
                LINKED_PRODUCT_ID = @LinkedProductId
            WHERE MODEL_ID = @ModelId AND OWNER_USER_ID = @OwnerUserId";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@ModelId", modelId);
        cmd.Parameters.AddWithValue("@OwnerUserId", ownerUserId);
        cmd.Parameters.AddWithValue("@Name", request.Name.Trim());
        cmd.Parameters.AddWithValue("@Description", (object?)request.Description?.Trim() ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Category", (object?)request.Category?.Trim() ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@IsPublic", request.IsPublic);
        cmd.Parameters.AddWithValue("@DefaultMaterialId", (object?)request.DefaultMaterialId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@LinkedProductId", (object?)request.LinkedProductId ?? DBNull.Value);

        await conn.OpenAsync();
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteModelAsync(int modelId, int ownerUserId)
    {
        const string sql = "DELETE FROM dbo.MODELS_3D WHERE MODEL_ID = @ModelId AND OWNER_USER_ID = @OwnerUserId";
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@ModelId", modelId);
        cmd.Parameters.AddWithValue("@OwnerUserId", ownerUserId);

        await conn.OpenAsync();
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task AddToMyListAsync(int userId, int modelId, string? customNote)
    {
        const string sql = @"
            IF EXISTS (SELECT 1 FROM dbo.USER_MODEL_LIST WHERE USER_ID = @UserId AND MODEL_ID = @ModelId)
                UPDATE dbo.USER_MODEL_LIST SET CUSTOM_NOTE = @CustomNote WHERE USER_ID = @UserId AND MODEL_ID = @ModelId;
            ELSE
                INSERT INTO dbo.USER_MODEL_LIST (USER_ID, MODEL_ID, CUSTOM_NOTE) VALUES (@UserId, @ModelId, @CustomNote);";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@UserId", userId);
        cmd.Parameters.AddWithValue("@ModelId", modelId);
        cmd.Parameters.AddWithValue("@CustomNote", (object?)customNote?.Trim() ?? DBNull.Value);

        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<bool> RemoveFromMyListAsync(int userId, int modelId)
    {
        const string sql = "DELETE FROM dbo.USER_MODEL_LIST WHERE USER_ID = @UserId AND MODEL_ID = @ModelId";
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@UserId", userId);
        cmd.Parameters.AddWithValue("@ModelId", modelId);

        await conn.OpenAsync();
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    private static Model3dDto MapModelDto(SqlDataReader reader, int currentUserId)
    {
        int ownerId = reader.GetInt32(reader.GetOrdinal("OWNER_USER_ID"));
        int addedAtOrdinal = reader.GetOrdinal("ADDED_AT");
        DateTime? addedAt = reader.IsDBNull(addedAtOrdinal) ? null : reader.GetDateTime(addedAtOrdinal);

        return new Model3dDto
        {
            ModelId = reader.GetInt32(reader.GetOrdinal("MODEL_ID")),
            OwnerUserId = ownerId,
            OwnerEmail = reader.GetString(reader.GetOrdinal("OWNER_EMAIL")),
            Name = reader.GetString(reader.GetOrdinal("NAME")),
            Description = reader.IsDBNull(reader.GetOrdinal("DESCRIPTION")) ? null : reader.GetString(reader.GetOrdinal("DESCRIPTION")),
            Category = reader.IsDBNull(reader.GetOrdinal("CATEGORY")) ? null : reader.GetString(reader.GetOrdinal("CATEGORY")),
            FileFormat = reader.GetString(reader.GetOrdinal("FILE_FORMAT")),
            FileSizeBytes = reader.GetInt64(reader.GetOrdinal("FILE_SIZE_BYTES")),
            VolumeCm3 = reader.GetDecimal(reader.GetOrdinal("VOLUME_CM3")),
            SurfaceAreaCm2 = reader.GetDecimal(reader.GetOrdinal("SURFACE_AREA_CM2")),
            DimXMm = reader.GetDecimal(reader.GetOrdinal("DIM_X_MM")),
            DimYMm = reader.GetDecimal(reader.GetOrdinal("DIM_Y_MM")),
            DimZMm = reader.GetDecimal(reader.GetOrdinal("DIM_Z_MM")),
            TriangleCount = reader.GetInt32(reader.GetOrdinal("TRIANGLE_COUNT")),
            IsPublic = reader.GetBoolean(reader.GetOrdinal("IS_PUBLIC")),
            DefaultMaterialId = reader.IsDBNull(reader.GetOrdinal("DEFAULT_MATERIAL_ID")) ? null : reader.GetDecimal(reader.GetOrdinal("DEFAULT_MATERIAL_ID")),
            LinkedProductId = reader.IsDBNull(reader.GetOrdinal("LINKED_PRODUCT_ID")) ? null : reader.GetDecimal(reader.GetOrdinal("LINKED_PRODUCT_ID")),
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("CREATED_AT")),
            IsOwner = ownerId == currentUserId,
            IsInMyList = addedAt.HasValue,
            CustomNote = reader.IsDBNull(reader.GetOrdinal("CUSTOM_NOTE")) ? null : reader.GetString(reader.GetOrdinal("CUSTOM_NOTE")),
            AddedToMyListAt = addedAt
        };
    }
}
