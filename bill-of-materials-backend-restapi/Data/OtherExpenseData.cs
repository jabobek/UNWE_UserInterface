using bill_of_materials_backend_restapi.DbAccess;
using bill_of_materials_backend_restapi.Models;
using Microsoft.Data.SqlClient;

namespace bill_of_materials_backend_restapi.Data;

public class OtherExpenseData : IOtherExpenseData
{
    private readonly ISqlDataAccess _db;

    public OtherExpenseData(ISqlDataAccess db)
    {
        _db = db;
    }

    private static OtherExpense MapOtherExpense(SqlDataReader reader) => new()
    {
        ProductId = reader.GetDecimal(reader.GetOrdinal("PRODUCT_ID")),
        ExpenseId = reader.GetDecimal(reader.GetOrdinal("EXPENCE_ID")),
        ExprenceValue = reader.GetDecimal(reader.GetOrdinal("EXPRENCE_VALUE"))
    };

    public Task<IEnumerable<OtherExpense>> GetOtherExpensesAsync()
    {
        const string sql = "SELECT PRODUCT_ID, EXPENCE_ID, EXPRENCE_VALUE FROM OTHER_EXPENCES";
        return _db.LoadDataAsync(sql, MapOtherExpense);
    }

    public Task<IEnumerable<OtherExpense>> GetOtherExpensesByProductIdAsync(decimal productId)
    {
        const string sql = "SELECT PRODUCT_ID, EXPENCE_ID, EXPRENCE_VALUE FROM OTHER_EXPENCES WHERE PRODUCT_ID = @ProductId";
        return _db.LoadDataAsync(sql, MapOtherExpense, new SqlParameter("@ProductId", productId));
    }

    public Task InsertOtherExpenseAsync(OtherExpense otherExpense)
    {
        const string sql = @"INSERT INTO OTHER_EXPENCES (PRODUCT_ID, EXPENCE_ID, EXPRENCE_VALUE)
                             VALUES (@ProductId, @ExpenseId, @ExprenceValue)";
        return _db.SaveDataAsync(sql,
            new SqlParameter("@ProductId", otherExpense.ProductId),
            new SqlParameter("@ExpenseId", otherExpense.ExpenseId),
            new SqlParameter("@ExprenceValue", otherExpense.ExprenceValue));
    }

    public Task UpdateOtherExpenseAsync(OtherExpense otherExpense)
    {
        const string sql = @"UPDATE OTHER_EXPENCES
                             SET EXPRENCE_VALUE = @ExprenceValue
                             WHERE PRODUCT_ID = @ProductId AND EXPENCE_ID = @ExpenseId";
        return _db.SaveDataAsync(sql,
            new SqlParameter("@ProductId", otherExpense.ProductId),
            new SqlParameter("@ExpenseId", otherExpense.ExpenseId),
            new SqlParameter("@ExprenceValue", otherExpense.ExprenceValue));
    }

    public Task DeleteOtherExpenseAsync(decimal productId, decimal expenseId)
    {
        const string sql = "DELETE FROM OTHER_EXPENCES WHERE PRODUCT_ID = @ProductId AND EXPENCE_ID = @ExpenseId";
        return _db.SaveDataAsync(sql,
            new SqlParameter("@ProductId", productId),
            new SqlParameter("@ExpenseId", expenseId));
    }
}