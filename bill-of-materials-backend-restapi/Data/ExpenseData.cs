using bill_of_materials_backend_restapi.DbAccess;
using bill_of_materials_backend_restapi.Models;
using Microsoft.Data.SqlClient;

namespace bill_of_materials_backend_restapi.Data;

public class ExpenseData : IExpenseData
{
    private readonly ISqlDataAccess _db;

    public ExpenseData(ISqlDataAccess db)
    {
        _db = db;
    }

    private static Expense MapExpense(SqlDataReader reader) => new()
    {
        ExpenseId = reader.GetDecimal(reader.GetOrdinal("EXPENCE_ID")),
        ExpenseName = reader.GetString(reader.GetOrdinal("EXPENCE_NAME"))
    };

    public Task<IEnumerable<Expense>> GetExpensesAsync()
    {
        const string sql = "SELECT EXPENCE_ID, EXPENCE_NAME FROM EXPENCES";
        return _db.LoadDataAsync(sql, MapExpense);
    }

    public async Task<Expense?> GetExpenseByIdAsync(decimal id)
    {
        const string sql = "SELECT EXPENCE_ID, EXPENCE_NAME FROM EXPENCES WHERE EXPENCE_ID = @Id";
        var items = await _db.LoadDataAsync(sql, MapExpense, new SqlParameter("@Id", id));
        return items.FirstOrDefault();
    }

    public Task InsertExpenseAsync(Expense expense)
    {
        const string sql = "INSERT INTO EXPENCES (EXPENCE_ID, EXPENCE_NAME) VALUES (@Id, @Name)";
        return _db.SaveDataAsync(sql,
            new SqlParameter("@Id", expense.ExpenseId),
            new SqlParameter("@Name", expense.ExpenseName));
    }

    public Task UpdateExpenseAsync(Expense expense)
    {
        const string sql = "UPDATE EXPENCES SET EXPENCE_NAME = @Name WHERE EXPENCE_ID = @Id";
        return _db.SaveDataAsync(sql,
            new SqlParameter("@Id", expense.ExpenseId),
            new SqlParameter("@Name", expense.ExpenseName));
    }

    public Task DeleteExpenseAsync(decimal id)
    {
        const string sql = "DELETE FROM EXPENCES WHERE EXPENCE_ID = @Id";
        return _db.SaveDataAsync(sql, new SqlParameter("@Id", id));
    }
}