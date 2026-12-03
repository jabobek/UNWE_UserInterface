using System.ComponentModel.DataAnnotations;

namespace BomCalculatorService.Models;

public sealed class ProductCostBreakdownDto
{
    public decimal ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public DateTime CalculationDate { get; init; }
    public int Quantity { get; init; }
    public List<BomMaterialLineDto> Materials { get; init; } = [];
    public List<BomExpenseLineDto> Expenses { get; init; } = [];
    public decimal UnitMaterialCost { get; init; }
    public decimal TotalMaterialCost { get; init; }
    public decimal TotalOtherExpenses { get; init; }
    public decimal GrandTotalCost { get; init; }
    public decimal UnitTotalCost { get; init; }
}

public sealed class BomMaterialLineDto
{
    public decimal MaterialId { get; init; }
    public string MaterialName { get; init; } = string.Empty;
    public string? MaterialMeasure { get; init; }
    public decimal BomQty { get; init; }
    public decimal UnitPrice { get; init; }
    public DateTime? EffectivePriceDate { get; init; }
    public decimal LineMaterialCost { get; init; }
}

public sealed class BomExpenseLineDto
{
    public decimal ExpenseId { get; init; }
    public string ExpenseName { get; init; } = string.Empty;
    public decimal ExpenseValue { get; init; }
}

public sealed class UpsertBomItemRequest
{
    [Range(1, double.MaxValue)]
    public decimal MaterialId { get; set; }

    [Range(0, 9999999)]
    public decimal Quantity { get; set; }
}

public sealed class UpsertProductExpenseRequest
{
    [Range(1, double.MaxValue)]
    public decimal ExpenseId { get; set; }

    [Range(0, 99999999)]
    public decimal ExpenseValue { get; set; }
}

public sealed class CalculateModelRequest
{
    [Range(1, int.MaxValue)]
    public int ModelId { get; set; }

    [Required, MinLength(1)]
    public List<decimal> MaterialIds { get; set; } = [];

    [Range(1, 100)]
    public decimal InfillPercent { get; set; } = 100;

    [Range(0, 500)]
    public decimal WasteFactorPercent { get; set; } = 0;

    [Range(1, 1000000)]
    public int Quantity { get; set; } = 1;

    public DateTime? AsOfDate { get; set; }
    public List<UpsertProductExpenseRequest>? AdditionalExpenses { get; set; }
}

public sealed class ModelMaterialEstimateDto
{
    public decimal MaterialId { get; init; }
    public string MaterialName { get; init; } = string.Empty;
    public string? MaterialMeasure { get; init; }
    public decimal MaterialDensity { get; init; }
    public decimal LatestUnitPrice { get; init; }
    public DateTime? EffectivePriceDate { get; init; }
    public decimal EffectiveVolumeCm3 { get; init; }
    public decimal WeightGramsPerUnit { get; init; }
    public decimal BomQuantityPerUnit { get; init; }
    public decimal MaterialCostPerUnit { get; init; }
    public decimal TotalMaterialCost { get; init; }
    public decimal FixedOtherExpenses { get; init; }
    public decimal GrandTotalCost { get; init; }
    public decimal TotalCostPerUnit { get; init; }
}

public sealed class CalculateModelResponse
{
    public int ModelId { get; init; }
    public string ModelName { get; init; } = string.Empty;
    public decimal VolumeCm3 { get; init; }
    public decimal InfillPercent { get; init; }
    public decimal WasteFactorPercent { get; init; }
    public int Quantity { get; init; }
    public DateTime AsOfDate { get; init; }
    public List<ModelMaterialEstimateDto> Estimates { get; init; } = [];
}

public sealed class SaveModelAsProductRequest
{
    [Range(1, int.MaxValue)]
    public int ModelId { get; set; }

    [Required, MaxLength(50)]
    public string ProductName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? ProductDescription { get; set; }

    [Range(1, double.MaxValue)]
    public decimal MaterialId { get; set; }

    [Range(1, 100)]
    public decimal InfillPercent { get; set; } = 100;

    [Range(0, 500)]
    public decimal WasteFactorPercent { get; set; } = 0;

    public List<UpsertProductExpenseRequest>? AdditionalExpenses { get; set; }
}
