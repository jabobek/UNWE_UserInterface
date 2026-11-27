namespace bill_of_materials_backend_restapi.Models;

public class Expense
{
    public decimal ExpenseId { get; set; }
    public string ExpenseName { get; set; } = string.Empty;
}