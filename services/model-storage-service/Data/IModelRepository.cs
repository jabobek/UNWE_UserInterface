using ModelStorageService.Models;

namespace ModelStorageService.Data;

public interface IModelRepository
{
    Task<QuotaStatusDto> GetQuotaAsync(int userId);
    Task<IReadOnlyList<Model3dDto>> GetPublicLibraryAsync(int currentUserId, string? search, string? format, string? category);
    Task<IReadOnlyList<Model3dDto>> GetMyModelsAsync(int currentUserId);
    Task<Model3dDto?> GetModelByIdAsync(int modelId, int currentUserId);
    Task<ModelStorageRecord?> GetStorageRecordAsync(int modelId);
    Task<int> InsertModelAsync(
        int ownerUserId,
        string name,
        string? description,
        string? category,
        string fileFormat,
        string storagePath,
        long fileSizeBytes,
        GeometryMetrics metrics,
        bool isPublic,
        decimal? defaultMaterialId);
    Task<bool> UpdateModelAsync(int modelId, int ownerUserId, UpdateModelRequest request);
    Task<bool> DeleteModelAsync(int modelId, int ownerUserId);
    Task AddToMyListAsync(int userId, int modelId, string? customNote);
    Task<bool> RemoveFromMyListAsync(int userId, int modelId);
}
