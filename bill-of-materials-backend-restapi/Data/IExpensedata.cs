using bill_of_materials_backend_restapi.Models;

namespace bill_of_materials_backend_restapi.Data;

public interface IExpenseData
{
    Task<IEnumerable<Expense>> GetExpensesAsync();
    Task<Expense?> GetExpenseByIdAsync(decimal id);
    Task InsertExpenseAsync(Expense expense);
    Task UpdateExpenseAsync(Expense expense);
    Task DeleteExpenseAsync(decimal id);
}