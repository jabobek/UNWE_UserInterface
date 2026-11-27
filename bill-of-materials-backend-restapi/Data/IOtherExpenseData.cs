using bill_of_materials_backend_restapi.Models;

namespace bill_of_materials_backend_restapi.Data;

public interface IOtherExpenseData
{
    Task<IEnumerable<OtherExpense>> GetOtherExpensesAsync();
    Task<IEnumerable<OtherExpense>> GetOtherExpensesByProductIdAsync(decimal productId);
    Task InsertOtherExpenseAsync(OtherExpense otherExpense);
    Task UpdateOtherExpenseAsync(OtherExpense otherExpense);
    Task DeleteOtherExpenseAsync(decimal productId, decimal expenseId);
}