namespace bill_of_materials_backend_restapi.Models;

public class BomLineDetail
{
    public decimal MaterialId { get; set; }
    public string MaterialName { get; set; } = string.Empty;
    public string? MaterialMeasure { get; set; }
    public decimal BomQty { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal => Math.Round(BomQty * UnitPrice, 2);
}

public class ExpenseLineDetail
{
    public decimal ExpenseId { get; set; }
    public string ExpenseName { get; set; } = string.Empty;
    public decimal ExprenceValue { get; set; }
}

public class ProductBreakdown
{
    public decimal ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? ProductDescription { get; set; }
    public List<BomLineDetail> Materials { get; set; } = new();
    public List<ExpenseLineDetail> Expenses { get; set; } = new();
    public decimal TotalMaterialsCost { get; set; }
    public decimal TotalOtherExpenses { get; set; }
    public decimal TotalProductionCost { get; set; }
}