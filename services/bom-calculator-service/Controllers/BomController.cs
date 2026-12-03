using BomCalculatorService.Data;
using BomCalculatorService.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace BomCalculatorService.Controllers;

[ApiController]
[Route("api/bom")]
[Authorize]
public sealed class BomController : ControllerBase
{
    private readonly IBomRepository _repo;

    public BomController(IBomRepository repo)
    {
        _repo = repo;
    }

    [HttpGet("products/{productId:decimal}")]
    public async Task<ActionResult<ProductCostBreakdownDto>> GetProductCost(
        decimal productId,
        [FromQuery] DateTime? asOfDate = null,
        [FromQuery] int quantity = 1)
    {
        if (quantity < 1)
        {
            return BadRequest(new { message = "Quantity must be at least 1." });
        }

        ProductCostBreakdownDto? breakdown = await _repo.GetProductBreakdownAsync(productId, asOfDate, quantity);
        return breakdown is null ? NotFound() : Ok(breakdown);
    }

    [HttpPut("products/{productId:decimal}/items")]
    public async Task<IActionResult> UpsertBomItem(decimal productId, [FromBody] UpsertBomItemRequest request)
    {
        try
        {
            await _repo.UpsertBomItemAsync(productId, request.MaterialId, request.Quantity);
            return NoContent();
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return BadRequest(new { message = "Referenced product or material does not exist." });
        }
    }

    [HttpDelete("products/{productId:decimal}/items/{materialId:decimal}")]
    public async Task<IActionResult> DeleteBomItem(decimal productId, decimal materialId)
    {
        await _repo.UpsertBomItemAsync(productId, materialId, 0m);
        return NoContent();
    }

    [HttpPut("products/{productId:decimal}/expenses")]
    public async Task<IActionResult> UpsertProductExpense(decimal productId, [FromBody] UpsertProductExpenseRequest request)
    {
        try
        {
            await _repo.UpsertProductExpenseAsync(productId, request.ExpenseId, request.ExpenseValue);
            return NoContent();
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return BadRequest(new { message = "Referenced product or expense does not exist." });
        }
    }

    [HttpDelete("products/{productId:decimal}/expenses/{expenseId:decimal}")]
    public async Task<IActionResult> DeleteProductExpense(decimal productId, decimal expenseId)
    {
        await _repo.UpsertProductExpenseAsync(productId, expenseId, 0m);
        return NoContent();
    }

    [HttpPost("calculate-model")]
    public async Task<ActionResult<CalculateModelResponse>> CalculateModel([FromBody] CalculateModelRequest request)
    {
        if (!TryGetCurrentUserId(out int userId)) return Unauthorized();

        var model = await _repo.GetModelGeometryForCalcAsync(request.ModelId);
        if (model is null) return NotFound(new { message = "3D model not found." });
        if (model.Value.OwnerUserId != userId && !model.Value.IsPublic) return Forbid();

        DateTime effectiveDate = (request.AsOfDate ?? DateTime.UtcNow).Date;
        decimal fixedExpenses = request.AdditionalExpenses?.Where(e => e.ExpenseValue > 0).Sum(e => e.ExpenseValue) ?? 0m;
        decimal effectiveVolumeCm3 = model.Value.VolumeCm3
            * (request.InfillPercent / 100m)
            * (1m + request.WasteFactorPercent / 100m);

        var estimates = new List<ModelMaterialEstimateDto>();
        foreach (decimal materialId in request.MaterialIds.Distinct())
        {
            var pricing = await _repo.GetMaterialPricingAsync(materialId, effectiveDate);
            if (pricing is null)
            {
                return NotFound(new { message = $"Material {materialId} not found." });
            }

            decimal weightGrams = effectiveVolumeCm3 * pricing.Value.Density;
            decimal bomQty = ComputeBomQuantityByMeasure(effectiveVolumeCm3, weightGrams, pricing.Value.MaterialMeasure);
            decimal unitMatCost = Math.Round(bomQty * pricing.Value.LatestPrice, 2);
            decimal totalMatCost = Math.Round(unitMatCost * request.Quantity, 2);
            decimal grandTotal = Math.Round(totalMatCost + fixedExpenses, 2);
            decimal perUnitTotal = Math.Round(grandTotal / request.Quantity, 2);

            estimates.Add(new ModelMaterialEstimateDto
            {
                MaterialId = pricing.Value.MaterialId,
                MaterialName = pricing.Value.MaterialName,
                MaterialMeasure = pricing.Value.MaterialMeasure,
                MaterialDensity = pricing.Value.Density,
                LatestUnitPrice = pricing.Value.LatestPrice,
                EffectivePriceDate = pricing.Value.PriceDate,
                EffectiveVolumeCm3 = Math.Round(effectiveVolumeCm3, 4),
                WeightGramsPerUnit = Math.Round(weightGrams, 4),
                BomQuantityPerUnit = Math.Round(bomQty, 3),
                MaterialCostPerUnit = unitMatCost,
                TotalMaterialCost = totalMatCost,
                FixedOtherExpenses = Math.Round(fixedExpenses, 2),
                GrandTotalCost = grandTotal,
                TotalCostPerUnit = perUnitTotal
            });
        }

        return Ok(new CalculateModelResponse
        {
            ModelId = request.ModelId,
            ModelName = model.Value.Name,
            VolumeCm3 = model.Value.VolumeCm3,
            InfillPercent = request.InfillPercent,
            WasteFactorPercent = request.WasteFactorPercent,
            Quantity = request.Quantity,
            AsOfDate = effectiveDate,
            Estimates = estimates
        });
    }

    [HttpPost("save-model-as-product")]
    public async Task<ActionResult<ProductCostBreakdownDto>> SaveModelAsProduct([FromBody] SaveModelAsProductRequest request)
    {
        if (!TryGetCurrentUserId(out int userId)) return Unauthorized();

        var model = await _repo.GetModelGeometryForCalcAsync(request.ModelId);
        if (model is null) return NotFound(new { message = "3D model not found." });
        if (model.Value.OwnerUserId != userId && !model.Value.IsPublic) return Forbid();

        var pricing = await _repo.GetMaterialPricingAsync(request.MaterialId, DateTime.UtcNow.Date);
        if (pricing is null) return NotFound(new { message = "Referenced material not found." });

        decimal effectiveVolumeCm3 = model.Value.VolumeCm3
            * (request.InfillPercent / 100m)
            * (1m + request.WasteFactorPercent / 100m);
        decimal weightGrams = effectiveVolumeCm3 * pricing.Value.Density;
        decimal bomQty = ComputeBomQuantityByMeasure(effectiveVolumeCm3, weightGrams, pricing.Value.MaterialMeasure);
        if (bomQty < 0.001m) bomQty = 0.001m;

        try
        {
            decimal productId = await _repo.SaveModelAsProductAsync(
                userId,
                request.ModelId,
                model.Value.OwnerUserId == userId,
                request.ProductName,
                request.ProductDescription,
                request.MaterialId,
                bomQty,
                request.AdditionalExpenses);

            ProductCostBreakdownDto? breakdown = await _repo.GetProductBreakdownAsync(productId, null, 1);
            return CreatedAtAction(nameof(GetProductCost), new { productId }, breakdown);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627 or 50000)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return BadRequest(new { message = "Invalid material or expense reference." });
        }
    }

    private static decimal ComputeBomQuantityByMeasure(decimal effectiveVolumeCm3, decimal weightGrams, string? measure)
    {
        return measure?.Trim().ToLowerInvariant() switch
        {
            "kg" => weightGrams / 1000m,
            "g" => weightGrams,
            _ => effectiveVolumeCm3
        };
    }

    private bool TryGetCurrentUserId(out int userId)
    {
        string? sub = User.FindFirst("sub")?.Value;
        return int.TryParse(sub, out userId);
    }
}
