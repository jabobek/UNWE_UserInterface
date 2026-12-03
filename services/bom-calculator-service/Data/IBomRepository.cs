using BomCalculatorService.Models;

namespace BomCalculatorService.Data;

public interface IBomRepository
{
    Task<ProductCostBreakdownDto?> GetProductBreakdownAsync(decimal productId, DateTime? asOfDate, int quantity);
    Task UpsertBomItemAsync(decimal productId, decimal materialId, decimal quantity);
    Task UpsertProductExpenseAsync(decimal productId, decimal expenseId, decimal expenseValue);
    Task<(int OwnerUserId, string Name, decimal VolumeCm3, bool IsPublic)?> GetModelGeometryForCalcAsync(int modelId);
    Task<(decimal MaterialId, string MaterialName, string? MaterialMeasure, decimal Density, decimal LatestPrice, DateTime? PriceDate)?>
        GetMaterialPricingAsync(decimal materialId, DateTime asOfDate);
    Task<decimal> SaveModelAsProductAsync(
        int currentUserId,
        int modelId,
        bool isModelOwner,
        string productName,
        string? productDescription,
        decimal materialId,
        decimal bomQuantity,
        IEnumerable<UpsertProductExpenseRequest>? expenses);
}
