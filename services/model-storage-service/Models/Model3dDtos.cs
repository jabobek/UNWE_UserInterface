using System.ComponentModel.DataAnnotations;

namespace ModelStorageService.Models;

public sealed class Model3dDto
{
    public int ModelId { get; init; }
    public int OwnerUserId { get; init; }
    public string OwnerEmail { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? Category { get; init; }
    public string FileFormat { get; init; } = string.Empty;
    public long FileSizeBytes { get; init; }
    public decimal VolumeCm3 { get; init; }
    public decimal SurfaceAreaCm2 { get; init; }
    public decimal DimXMm { get; init; }
    public decimal DimYMm { get; init; }
    public decimal DimZMm { get; init; }
    public int TriangleCount { get; init; }
    public bool IsPublic { get; init; }
    public decimal? DefaultMaterialId { get; init; }
    public decimal? LinkedProductId { get; init; }
    public DateTime CreatedAt { get; init; }
    public bool IsOwner { get; init; }
    public bool IsInMyList { get; init; }
    public string? CustomNote { get; init; }
    public DateTime? AddedToMyListAt { get; init; }
}

public sealed class ModelStorageRecord
{
    public int ModelId { get; init; }
    public int OwnerUserId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string FileFormat { get; init; } = string.Empty;
    public string StoragePath { get; init; } = string.Empty;
    public bool IsPublic { get; init; }
}

public sealed class QuotaStatusDto
{
    public long UsedBytes { get; init; }
    public long QuotaBytes { get; init; }
    public long RemainingBytes { get; init; }
    public int OwnedModelCount { get; init; }
}

public sealed class UpdateModelRequest
{
    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [MaxLength(100)]
    public string? Category { get; set; }

    public bool IsPublic { get; set; }
    public decimal? DefaultMaterialId { get; set; }
    public decimal? LinkedProductId { get; set; }
}

public sealed class AddToMyListRequest
{
    [MaxLength(500)]
    public string? CustomNote { get; set; }
}

public sealed class GeometryMetrics
{
    public decimal VolumeCm3 { get; init; }
    public decimal SurfaceAreaCm2 { get; init; }
    public decimal DimXMm { get; init; }
    public decimal DimYMm { get; init; }
    public decimal DimZMm { get; init; }
    public int TriangleCount { get; init; }
}
