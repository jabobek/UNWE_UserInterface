using System.ComponentModel.DataAnnotations;

namespace CatalogService.Models;

public sealed class ProductDto
{
    public decimal ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public string? ProductDescription { get; init; }
}

public sealed class SaveProductRequest
{
    [Required, MaxLength(50)]
    public string ProductName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? ProductDescription { get; set; }
}

public sealed class MaterialDto
{
    public decimal MaterialId { get; init; }
    public string MaterialName { get; init; } = string.Empty;
    public string? MaterialDescription { get; init; }
    public string? MaterialMeasure { get; init; }
    public decimal? MaterialDensity { get; init; }
    public decimal? LatestPrice { get; init; }
    public bool IsUsedInBom { get; init; }
}

public sealed class CreateMaterialRequest
{
    [Required, MaxLength(50)]
    public string MaterialName { get; set; } = string.Empty;

    [MaxLength(400)]
    public string? MaterialDescription { get; set; }

    [MaxLength(20)]
    public string? MaterialMeasure { get; set; }

    [Range(0.0001, 100000)]
    public decimal? MaterialDensity { get; set; }

    [Range(0, 99999999)]
    public decimal InitialPrice { get; set; }

    public DateTime? PriceDate { get; set; }
}

public sealed class UpdateMaterialRequest
{
    [Required, MaxLength(50)]
    public string MaterialName { get; set; } = string.Empty;

    [MaxLength(400)]
    public string? MaterialDescription { get; set; }

    [MaxLength(20)]
    public string? MaterialMeasure { get; set; }

    [Range(0.0001, 100000)]
    public decimal? MaterialDensity { get; set; }
}

public sealed class PriceListDto
{
    public decimal MaterialId { get; init; }
    public string MaterialName { get; init; } = string.Empty;
    public DateTime PriceDate { get; init; }
    public decimal PricePrice { get; init; }
}

public sealed class CreatePriceListRequest
{
    [Range(1, double.MaxValue)]
    public decimal MaterialId { get; set; }

    [Required]
    public DateTime PriceDate { get; set; }

    [Range(0, 99999999)]
    public decimal PricePrice { get; set; }
}

public sealed class UpdatePriceListRequest
{
    [Range(1, double.MaxValue)]
    public decimal MaterialId { get; set; }

    [Required]
    public DateTime OriginalPriceDate { get; set; }

    [Range(0, 99999999)]
    public decimal OriginalPricePrice { get; set; }

    [Required]
    public DateTime NewPriceDate { get; set; }

    [Range(0, 99999999)]
    public decimal NewPricePrice { get; set; }
}

public sealed class ExpenseDto
{
    public decimal ExpenseId { get; init; }
    public string ExpenseName { get; init; } = string.Empty;
    public bool IsUsedInOtherExpenses { get; init; }
}

public sealed class SaveExpenseRequest
{
    [Required, MaxLength(20)]
    public string ExpenseName { get; set; } = string.Empty;
}
