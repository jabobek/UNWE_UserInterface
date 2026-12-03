using System.Security.Claims;
using BomCalculatorService.Controllers;
using BomCalculatorService.Data;
using BomCalculatorService.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BomCalculatorService.Tests;

public class BomControllerTests
{
    private static BomController CreateController(IBomRepository repo, int userId = 1)
    {
        return new BomController(repo)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                    [
                        new Claim("sub", userId.ToString()),
                        new Claim("role", "User")
                    ], "TestAuth"))
                }
            }
        };
    }

    [Fact]
    public async Task GetProductCost_WithAsOfDateAndBatchQuantity_ReturnsExpectedBreakdown()
    {
        var asOf = new DateTime(2025, 6, 15);
        var repo = new FakeBomRepository
        {
            BreakdownFactory = (productId, date, qty) =>
            {
                // Historical price lookup by AsOfDate
                decimal unitPrice = date <= new DateTime(2025, 1, 1) ? 10m : 15m;
                decimal unitMatCost = 2m * unitPrice;
                decimal totalMatCost = Math.Round(unitMatCost * qty, 2);
                decimal fixedExpenses = 50m;
                decimal grandTotal = Math.Round(totalMatCost + fixedExpenses, 2);

                return new ProductCostBreakdownDto
                {
                    ProductId = productId,
                    ProductName = "Test Assembly",
                    CalculationDate = date ?? DateTime.UtcNow.Date,
                    Quantity = qty,
                    UnitMaterialCost = unitMatCost,
                    TotalMaterialCost = totalMatCost,
                    TotalOtherExpenses = fixedExpenses,
                    GrandTotalCost = grandTotal,
                    UnitTotalCost = Math.Round(grandTotal / qty, 2)
                };
            }
        };

        var controller = CreateController(repo);
        var result = await controller.GetProductCost(100m, asOf, quantity: 10);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var dto = Assert.IsType<ProductCostBreakdownDto>(ok.Value);
        Assert.Equal(asOf, dto.CalculationDate);
        Assert.Equal(10, dto.Quantity);
        Assert.Equal(30m, dto.UnitMaterialCost);
        Assert.Equal(300m, dto.TotalMaterialCost);
        Assert.Equal(50m, dto.TotalOtherExpenses);
        Assert.Equal(350m, dto.GrandTotalCost);
        Assert.Equal(35m, dto.UnitTotalCost);
    }

    [Fact]
    public async Task GetProductCost_InvalidQuantity_ReturnsBadRequest()
    {
        var controller = CreateController(new FakeBomRepository());
        var result = await controller.GetProductCost(1m, null, quantity: 0);

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task CalculateModel_AppliesInfillWasteDensityBatchAndFixedExpenses()
    {
        var repo = new FakeBomRepository
        {
            ModelGeometry = (OwnerUserId: 1, Name: "Gearbox Housing", VolumeCm3: 100m, IsPublic: false),
            Materials =
            {
                [1m] = (1m, "PLA Filament", "kg", 1.24m, 25m, new DateTime(2025, 1, 1)),
                [2m] = (2m, "Aluminum 6061", "g", 2.70m, 0.05m, new DateTime(2025, 1, 1))
            }
        };

        var controller = CreateController(repo, userId: 1);
        var request = new CalculateModelRequest
        {
            ModelId = 5,
            MaterialIds = [1m, 2m],
            InfillPercent = 50m,
            WasteFactorPercent = 10m,
            Quantity = 4,
            AsOfDate = new DateTime(2025, 3, 1),
            AdditionalExpenses =
            [
                new UpsertProductExpenseRequest { ExpenseId = 1m, ExpenseValue = 20m },
                new UpsertProductExpenseRequest { ExpenseId = 2m, ExpenseValue = 10m }
            ]
        };

        var result = await controller.CalculateModel(request);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<CalculateModelResponse>(ok.Value);
        Assert.Equal(2, response.Estimates.Count);

        // Effective volume = 100 * 0.50 * 1.10 = 55.0 cm3
        var pla = response.Estimates[0];
        Assert.Equal(55.0000m, pla.EffectiveVolumeCm3);
        // Weight = 55 * 1.24 = 68.2 g -> 0.0682 kg * 25 = 1.705 -> 1.70 per unit (banker's rounding)
        Assert.Equal(68.2000m, pla.WeightGramsPerUnit);
        Assert.Equal(0.068m, pla.BomQuantityPerUnit);
        Assert.Equal(1.70m, pla.MaterialCostPerUnit);
        Assert.Equal(6.80m, pla.TotalMaterialCost);
        Assert.Equal(30.00m, pla.FixedOtherExpenses);
        Assert.Equal(36.80m, pla.GrandTotalCost);
        Assert.Equal(9.20m, pla.TotalCostPerUnit);

        var alu = response.Estimates[1];
        // Weight = 55 * 2.70 = 148.5 g -> 148.5 * 0.05 = 7.425 -> 7.42 per unit (banker's rounding)
        Assert.Equal(148.5000m, alu.WeightGramsPerUnit);
        Assert.Equal(7.42m, alu.MaterialCostPerUnit);
        Assert.Equal(29.68m, alu.TotalMaterialCost);
        Assert.Equal(59.68m, alu.GrandTotalCost);
        Assert.Equal(14.92m, alu.TotalCostPerUnit);
    }

    [Fact]
    public async Task CalculateModel_PrivateModelOwnedByAnotherUser_ReturnsForbid()
    {
        var repo = new FakeBomRepository
        {
            ModelGeometry = (OwnerUserId: 99, Name: "Secret Part", VolumeCm3: 25m, IsPublic: false)
        };

        var controller = CreateController(repo, userId: 1);
        var result = await controller.CalculateModel(new CalculateModelRequest
        {
            ModelId = 7,
            MaterialIds = [1m]
        });

        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task CalculateModel_PublicModelOwnedByAnotherUser_ReturnsOk()
    {
        var repo = new FakeBomRepository
        {
            ModelGeometry = (OwnerUserId: 99, Name: "Public Part", VolumeCm3: 10m, IsPublic: true),
            Materials =
            {
                [1m] = (1m, "PLA", "kg", 1.24m, 20m, new DateTime(2025, 1, 1))
            }
        };

        var controller = CreateController(repo, userId: 1);
        var result = await controller.CalculateModel(new CalculateModelRequest
        {
            ModelId = 8,
            MaterialIds = [1m]
        });

        Assert.IsType<OkObjectResult>(result.Result);
    }

    private sealed class FakeBomRepository : IBomRepository
    {
        public Func<decimal, DateTime?, int, ProductCostBreakdownDto?>? BreakdownFactory { get; set; }
        public (int OwnerUserId, string Name, decimal VolumeCm3, bool IsPublic)? ModelGeometry { get; set; }
        public Dictionary<decimal, (decimal MaterialId, string MaterialName, string? MaterialMeasure, decimal Density, decimal LatestPrice, DateTime? PriceDate)> Materials { get; } = [];

        public Task<ProductCostBreakdownDto?> GetProductBreakdownAsync(decimal productId, DateTime? asOfDate, int quantity)
            => Task.FromResult(BreakdownFactory?.Invoke(productId, asOfDate, quantity));

        public Task UpsertBomItemAsync(decimal productId, decimal materialId, decimal quantity)
            => Task.CompletedTask;

        public Task UpsertProductExpenseAsync(decimal productId, decimal expenseId, decimal expenseValue)
            => Task.CompletedTask;

        public Task<(int OwnerUserId, string Name, decimal VolumeCm3, bool IsPublic)?> GetModelGeometryForCalcAsync(int modelId)
            => Task.FromResult(ModelGeometry);

        public Task<(decimal MaterialId, string MaterialName, string? MaterialMeasure, decimal Density, decimal LatestPrice, DateTime? PriceDate)?>
            GetMaterialPricingAsync(decimal materialId, DateTime asOfDate)
            => Task.FromResult(Materials.TryGetValue(materialId, out var m) ? m : ((decimal, string, string?, decimal, decimal, DateTime?)?)null);

        public Task<decimal> SaveModelAsProductAsync(
            int currentUserId,
            int modelId,
            bool isModelOwner,
            string productName,
            string? productDescription,
            decimal materialId,
            decimal bomQuantity,
            IEnumerable<UpsertProductExpenseRequest>? expenses)
            => Task.FromResult(1m);
    }
}
