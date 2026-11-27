using bill_of_materials_backend_restapi.DbAccess;
using bill_of_materials_backend_restapi.Models;
using Microsoft.Data.SqlClient;

namespace bill_of_materials_backend_restapi.Data;

public class ProductData : IProductData
{
    private readonly ISqlDataAccess _db;

    public ProductData(ISqlDataAccess db)
    {
        _db = db;
    }

    private static Product MapProduct(SqlDataReader reader) => new()
    {
        ProductId = reader.GetDecimal(reader.GetOrdinal("PRODUCT_ID")),
        ProductName = reader.GetString(reader.GetOrdinal("PRODUCT_NAME")),
        ProductDescription = reader.IsDBNull(reader.GetOrdinal("PRODUCT_DESCRIPTION"))
            ? null
            : reader.GetString(reader.GetOrdinal("PRODUCT_DESCRIPTION"))
    };

    public Task<IEnumerable<Product>> GetProductsAsync()
    {
        const string sql = "SELECT PRODUCT_ID, PRODUCT_NAME, PRODUCT_DESCRIPTION FROM PRODUCT";
        return _db.LoadDataAsync(sql, MapProduct);
    }

    public async Task<Product?> GetProductByIdAsync(decimal id)
    {
        const string sql = "SELECT PRODUCT_ID, PRODUCT_NAME, PRODUCT_DESCRIPTION FROM PRODUCT WHERE PRODUCT_ID = @Id";
        var items = await _db.LoadDataAsync(sql, MapProduct, new SqlParameter("@Id", id));
        return items.FirstOrDefault();
    }

    public Task InsertProductAsync(Product product)
    {
        const string sql = @"INSERT INTO PRODUCT (PRODUCT_ID, PRODUCT_NAME, PRODUCT_DESCRIPTION)
                             VALUES (@Id, @Name, @Description)";
        return _db.SaveDataAsync(sql,
            new SqlParameter("@Id", product.ProductId),
            new SqlParameter("@Name", product.ProductName),
            new SqlParameter("@Description", (object?)product.ProductDescription ?? DBNull.Value));
    }

    public Task UpdateProductAsync(Product product)
    {
        const string sql = @"UPDATE PRODUCT
                             SET PRODUCT_NAME = @Name,
                                 PRODUCT_DESCRIPTION = @Description
                             WHERE PRODUCT_ID = @Id";
        return _db.SaveDataAsync(sql,
            new SqlParameter("@Id", product.ProductId),
            new SqlParameter("@Name", product.ProductName),
            new SqlParameter("@Description", (object?)product.ProductDescription ?? DBNull.Value));
    }

    public Task DeleteProductAsync(decimal id)
    {
        const string sql = "DELETE FROM PRODUCT WHERE PRODUCT_ID = @Id";
        return _db.SaveDataAsync(sql, new SqlParameter("@Id", id));
    }


    public async Task<ProductBreakdown?> GetProductBreakdownAsync(decimal id)
    {
        var product = await GetProductByIdAsync(id);
        if (product == null) return null;

        const string bomSql = @"
            SELECT 
                b.MATERIAL_ID,
                m.MATERIAL_NAME,
                m.MATERIAL_MEASURE,
                b.BOM_QTY,
                ISNULL((SELECT TOP 1 p.PRICE_PRICE 
                        FROM PRICE_LIST p 
                        WHERE p.MATERIAL_ID = b.MATERIAL_ID 
                        ORDER BY p.PRICE_DATE DESC), 0) AS UNIT_PRICE
            FROM BOM b
            INNER JOIN MATERIALS m ON m.MATERIAL_ID = b.MATERIAL_ID
            WHERE b.PRODUCT_ID = @ProductId";

        var materials = (await _db.LoadDataAsync(bomSql, reader => new BomLineDetail
        {
            MaterialId = reader.GetDecimal(reader.GetOrdinal("MATERIAL_ID")),
            MaterialName = reader.GetString(reader.GetOrdinal("MATERIAL_NAME")),
            MaterialMeasure = reader.IsDBNull(reader.GetOrdinal("MATERIAL_MEASURE"))
                ? null
                : reader.GetString(reader.GetOrdinal("MATERIAL_MEASURE")),
            BomQty = reader.GetDecimal(reader.GetOrdinal("BOM_QTY")),
            UnitPrice = reader.GetDecimal(reader.GetOrdinal("UNIT_PRICE"))
        }, new SqlParameter("@ProductId", id))).ToList();

        const string expenseSql = @"
            SELECT 
                oe.EXPENCE_ID,
                e.EXPENCE_NAME,
                oe.EXPRENCE_VALUE
            FROM OTHER_EXPENCES oe
            INNER JOIN EXPENCES e ON e.EXPENCE_ID = oe.EXPENCE_ID
            WHERE oe.PRODUCT_ID = @ProductId";

        var expenses = (await _db.LoadDataAsync(expenseSql, reader => new ExpenseLineDetail
        {
            ExpenseId = reader.GetDecimal(reader.GetOrdinal("EXPENCE_ID")),
            ExpenseName = reader.GetString(reader.GetOrdinal("EXPENCE_NAME")),
            ExprenceValue = reader.GetDecimal(reader.GetOrdinal("EXPRENCE_VALUE"))
        }, new SqlParameter("@ProductId", id))).ToList();

        decimal totalMaterials = Math.Round(materials.Sum(m => m.LineTotal), 2);
        decimal totalExpenses = Math.Round(expenses.Sum(e => e.ExprenceValue), 2);

        return new ProductBreakdown
        {
            ProductId = product.ProductId,
            ProductName = product.ProductName,
            ProductDescription = product.ProductDescription,
            Materials = materials,
            Expenses = expenses,
            TotalMaterialsCost = totalMaterials,
            TotalOtherExpenses = totalExpenses,
            TotalProductionCost = totalMaterials + totalExpenses
        };
    }
}