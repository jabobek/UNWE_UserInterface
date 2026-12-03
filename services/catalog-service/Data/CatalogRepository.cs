using System.Data;
using CatalogService.Models;
using Microsoft.Data.SqlClient;

namespace CatalogService.Data;

public sealed class CatalogRepository
{
    private readonly string _connectionString;

    public CatalogRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Missing DefaultConnection string.");
    }

    // Products

    public async Task<IReadOnlyList<ProductDto>> GetProductsAsync()
    {
        const string sql = "SELECT PRODUCT_ID, PRODUCT_NAME, PRODUCT_DESCRIPTION FROM dbo.PRODUCT ORDER BY PRODUCT_ID DESC";
        var items = new List<ProductDto>();

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(MapProduct(reader));
        }
        return items;
    }

    public async Task<ProductDto?> GetProductByIdAsync(decimal id)
    {
        const string sql = "SELECT PRODUCT_ID, PRODUCT_NAME, PRODUCT_DESCRIPTION FROM dbo.PRODUCT WHERE PRODUCT_ID = @Id";
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapProduct(reader) : null;
    }

    public async Task<decimal> CreateProductAsync(SaveProductRequest request)
    {
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand("dbo.usp_AddProduct", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@ProductName", request.ProductName.Trim());
        cmd.Parameters.AddWithValue("@ProductDescription", (object?)request.ProductDescription?.Trim() ?? DBNull.Value);

        var outParam = new SqlParameter("@NewProductID", SqlDbType.Decimal)
        {
            Precision = 18,
            Scale = 0,
            Direction = ParameterDirection.Output
        };
        cmd.Parameters.Add(outParam);

        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
        return (decimal)outParam.Value;
    }

    public async Task<bool> UpdateProductAsync(decimal id, SaveProductRequest request)
    {
        const string sql = @"
            UPDATE dbo.PRODUCT
            SET PRODUCT_NAME = @Name,
                PRODUCT_DESCRIPTION = @Description
            WHERE PRODUCT_ID = @Id";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@Name", request.ProductName.Trim());
        cmd.Parameters.AddWithValue("@Description", (object?)request.ProductDescription?.Trim() ?? DBNull.Value);

        await conn.OpenAsync();
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteProductAsync(decimal id)
    {
        if (await GetProductByIdAsync(id) is null)
        {
            return false;
        }

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand("dbo.usp_DeleteProduct", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@ProductID", id);

        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
        return true;
    }

    private static ProductDto MapProduct(SqlDataReader reader) => new()
    {
        ProductId = reader.GetDecimal(reader.GetOrdinal("PRODUCT_ID")),
        ProductName = reader.GetString(reader.GetOrdinal("PRODUCT_NAME")),
        ProductDescription = reader.IsDBNull(reader.GetOrdinal("PRODUCT_DESCRIPTION"))
            ? null
            : reader.GetString(reader.GetOrdinal("PRODUCT_DESCRIPTION"))
    };

    // Materials

    private const string MaterialSelectSql = @"
        SELECT
            m.MATERIAL_ID,
            m.MATERIAL_NAME,
            m.MATERIAL_DESCRIPTION,
            m.MATERIAL_MEASURE,
            m.MATERIAL_DENSITY,
            (SELECT TOP 1 p.PRICE_PRICE
             FROM dbo.PRICE_LIST p
             WHERE p.MATERIAL_ID = m.MATERIAL_ID
             ORDER BY p.PRICE_DATE DESC, p.PRICE_PRICE DESC) AS LATEST_PRICE,
            CASE WHEN EXISTS (SELECT 1 FROM dbo.BOM b WHERE b.MATERIAL_ID = m.MATERIAL_ID)
                 THEN 1 ELSE 0 END AS IS_USED_IN_BOM
        FROM dbo.MATERIALS m";

    public async Task<IReadOnlyList<MaterialDto>> GetMaterialsAsync()
    {
        const string sql = MaterialSelectSql + " ORDER BY m.MATERIAL_NAME ASC";
        var items = new List<MaterialDto>();

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(MapMaterial(reader));
        }
        return items;
    }

    public async Task<MaterialDto?> GetMaterialByIdAsync(decimal id)
    {
        const string sql = MaterialSelectSql + " WHERE m.MATERIAL_ID = @Id";
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapMaterial(reader) : null;
    }

    public async Task<decimal> CreateMaterialWithPriceAsync(CreateMaterialRequest request)
    {
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand("dbo.usp_AddMaterialWithPrice", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@MaterialName", request.MaterialName.Trim());
        cmd.Parameters.AddWithValue("@MaterialDescription", (object?)request.MaterialDescription?.Trim() ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@MaterialMeasure", (object?)request.MaterialMeasure?.Trim() ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@MaterialDensity", (object?)request.MaterialDensity ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@InitialPrice", request.InitialPrice);
        cmd.Parameters.AddWithValue("@PriceDate", (object?)request.PriceDate?.Date ?? DBNull.Value);

        var outParam = new SqlParameter("@NewMaterialID", SqlDbType.Decimal)
        {
            Precision = 18,
            Scale = 0,
            Direction = ParameterDirection.Output
        };
        cmd.Parameters.Add(outParam);

        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
        return (decimal)outParam.Value;
    }

    public async Task<bool> IsMaterialUsedInBomAsync(decimal id)
    {
        const string sql = "SELECT COUNT(1) FROM dbo.BOM WHERE MATERIAL_ID = @Id";
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        await conn.OpenAsync();
        return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
    }

    public async Task<bool> IsMaterialReferencedByModelAsync(decimal id)
    {
        const string sql = "SELECT COUNT(1) FROM dbo.MODELS_3D WHERE DEFAULT_MATERIAL_ID = @Id";
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        await conn.OpenAsync();
        return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
    }

    public async Task<bool> UpdateMaterialAsync(decimal id, UpdateMaterialRequest request)
    {
        const string sql = @"
            UPDATE dbo.MATERIALS
            SET MATERIAL_NAME = @Name,
                MATERIAL_DESCRIPTION = @Description,
                MATERIAL_MEASURE = @Measure,
                MATERIAL_DENSITY = @Density
            WHERE MATERIAL_ID = @Id";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@Name", request.MaterialName.Trim());
        cmd.Parameters.AddWithValue("@Description", (object?)request.MaterialDescription?.Trim() ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Measure", (object?)request.MaterialMeasure?.Trim() ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Density", (object?)request.MaterialDensity ?? DBNull.Value);

        await conn.OpenAsync();
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteMaterialAsync(decimal id)
    {
        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        try
        {
            await using (var delPrices = new SqlCommand("DELETE FROM dbo.PRICE_LIST WHERE MATERIAL_ID = @Id", conn, (SqlTransaction)tx))
            {
                delPrices.Parameters.AddWithValue("@Id", id);
                await delPrices.ExecuteNonQueryAsync();
            }

            int affected;
            await using (var delMaterial = new SqlCommand("DELETE FROM dbo.MATERIALS WHERE MATERIAL_ID = @Id", conn, (SqlTransaction)tx))
            {
                delMaterial.Parameters.AddWithValue("@Id", id);
                affected = await delMaterial.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
            return affected > 0;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    private static MaterialDto MapMaterial(SqlDataReader reader) => new()
    {
        MaterialId = reader.GetDecimal(reader.GetOrdinal("MATERIAL_ID")),
        MaterialName = reader.GetString(reader.GetOrdinal("MATERIAL_NAME")),
        MaterialDescription = reader.IsDBNull(reader.GetOrdinal("MATERIAL_DESCRIPTION"))
            ? null
            : reader.GetString(reader.GetOrdinal("MATERIAL_DESCRIPTION")),
        MaterialMeasure = reader.IsDBNull(reader.GetOrdinal("MATERIAL_MEASURE"))
            ? null
            : reader.GetString(reader.GetOrdinal("MATERIAL_MEASURE")),
        MaterialDensity = reader.IsDBNull(reader.GetOrdinal("MATERIAL_DENSITY"))
            ? null
            : reader.GetDecimal(reader.GetOrdinal("MATERIAL_DENSITY")),
        LatestPrice = reader.IsDBNull(reader.GetOrdinal("LATEST_PRICE"))
            ? null
            : reader.GetDecimal(reader.GetOrdinal("LATEST_PRICE")),
        IsUsedInBom = reader.GetInt32(reader.GetOrdinal("IS_USED_IN_BOM")) == 1
    };

    // Price Lists

    public async Task<IReadOnlyList<PriceListDto>> GetPriceListsAsync(decimal? materialId)
    {
        string sql = @"
            SELECT p.MATERIAL_ID, m.MATERIAL_NAME, p.PRICE_DATE, p.PRICE_PRICE
            FROM dbo.PRICE_LIST p
            INNER JOIN dbo.MATERIALS m ON m.MATERIAL_ID = p.MATERIAL_ID";

        if (materialId.HasValue)
        {
            sql += " WHERE p.MATERIAL_ID = @MaterialId";
        }
        sql += " ORDER BY p.PRICE_DATE DESC, m.MATERIAL_NAME ASC";

        var items = new List<PriceListDto>();
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        if (materialId.HasValue)
        {
            cmd.Parameters.AddWithValue("@MaterialId", materialId.Value);
        }

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(new PriceListDto
            {
                MaterialId = reader.GetDecimal(reader.GetOrdinal("MATERIAL_ID")),
                MaterialName = reader.GetString(reader.GetOrdinal("MATERIAL_NAME")),
                PriceDate = reader.GetDateTime(reader.GetOrdinal("PRICE_DATE")),
                PricePrice = reader.GetDecimal(reader.GetOrdinal("PRICE_PRICE"))
            });
        }
        return items;
    }

    public async Task CreatePriceListAsync(CreatePriceListRequest request)
    {
        const string sql = @"
            INSERT INTO dbo.PRICE_LIST (MATERIAL_ID, PRICE_DATE, PRICE_PRICE)
            VALUES (@MaterialId, @PriceDate, @PricePrice)";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@MaterialId", request.MaterialId);
        cmd.Parameters.AddWithValue("@PriceDate", request.PriceDate.Date);
        cmd.Parameters.AddWithValue("@PricePrice", request.PricePrice);

        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<bool> UpdatePriceListAsync(UpdatePriceListRequest request)
    {
        const string sql = @"
            UPDATE dbo.PRICE_LIST
            SET PRICE_DATE = @NewPriceDate,
                PRICE_PRICE = @NewPricePrice
            WHERE MATERIAL_ID = @MaterialId
              AND PRICE_DATE = @OriginalPriceDate
              AND PRICE_PRICE = @OriginalPricePrice";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@MaterialId", request.MaterialId);
        cmd.Parameters.AddWithValue("@OriginalPriceDate", request.OriginalPriceDate.Date);
        cmd.Parameters.AddWithValue("@OriginalPricePrice", request.OriginalPricePrice);
        cmd.Parameters.AddWithValue("@NewPriceDate", request.NewPriceDate.Date);
        cmd.Parameters.AddWithValue("@NewPricePrice", request.NewPricePrice);

        await conn.OpenAsync();
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeletePriceListAsync(decimal materialId, DateTime priceDate, decimal pricePrice)
    {
        const string sql = @"
            DELETE FROM dbo.PRICE_LIST
            WHERE MATERIAL_ID = @MaterialId
              AND PRICE_DATE = @PriceDate
              AND PRICE_PRICE = @PricePrice";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@MaterialId", materialId);
        cmd.Parameters.AddWithValue("@PriceDate", priceDate.Date);
        cmd.Parameters.AddWithValue("@PricePrice", pricePrice);

        await conn.OpenAsync();
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    // Expenses

    public async Task<IReadOnlyList<ExpenseDto>> GetExpensesAsync()
    {
        const string sql = @"
            SELECT
                e.EXPENCE_ID,
                e.EXPENCE_NAME,
                CASE WHEN EXISTS (SELECT 1 FROM dbo.OTHER_EXPENCES oe WHERE oe.EXPENCE_ID = e.EXPENCE_ID)
                     THEN 1 ELSE 0 END AS IS_USED
            FROM dbo.EXPENCES e
            ORDER BY e.EXPENCE_NAME ASC";

        var items = new List<ExpenseDto>();
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(new ExpenseDto
            {
                ExpenseId = reader.GetDecimal(reader.GetOrdinal("EXPENCE_ID")),
                ExpenseName = reader.GetString(reader.GetOrdinal("EXPENCE_NAME")),
                IsUsedInOtherExpenses = reader.GetInt32(reader.GetOrdinal("IS_USED")) == 1
            });
        }
        return items;
    }

    public async Task<ExpenseDto?> GetExpenseByIdAsync(decimal id)
    {
        const string sql = @"
            SELECT
                e.EXPENCE_ID,
                e.EXPENCE_NAME,
                CASE WHEN EXISTS (SELECT 1 FROM dbo.OTHER_EXPENCES oe WHERE oe.EXPENCE_ID = e.EXPENCE_ID)
                     THEN 1 ELSE 0 END AS IS_USED
            FROM dbo.EXPENCES e
            WHERE e.EXPENCE_ID = @Id";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;

        return new ExpenseDto
        {
            ExpenseId = reader.GetDecimal(reader.GetOrdinal("EXPENCE_ID")),
            ExpenseName = reader.GetString(reader.GetOrdinal("EXPENCE_NAME")),
            IsUsedInOtherExpenses = reader.GetInt32(reader.GetOrdinal("IS_USED")) == 1
        };
    }

    public async Task<decimal> CreateExpenseAsync(SaveExpenseRequest request)
    {
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand("dbo.usp_AddExpense", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@ExpenseName", request.ExpenseName.Trim());

        var outParam = new SqlParameter("@NewExpenseID", SqlDbType.Decimal)
        {
            Precision = 18,
            Scale = 0,
            Direction = ParameterDirection.Output
        };
        cmd.Parameters.Add(outParam);

        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
        return (decimal)outParam.Value;
    }

    public async Task<bool> UpdateExpenseAsync(decimal id, SaveExpenseRequest request)
    {
        const string sql = "UPDATE dbo.EXPENCES SET EXPENCE_NAME = @Name WHERE EXPENCE_ID = @Id";
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@Name", request.ExpenseName.Trim());

        await conn.OpenAsync();
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> IsExpenseUsedAsync(decimal id)
    {
        const string sql = "SELECT COUNT(1) FROM dbo.OTHER_EXPENCES WHERE EXPENCE_ID = @Id";
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        await conn.OpenAsync();
        return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
    }

    public async Task<bool> DeleteExpenseAsync(decimal id)
    {
        const string sql = "DELETE FROM dbo.EXPENCES WHERE EXPENCE_ID = @Id";
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);

        await conn.OpenAsync();
        return await cmd.ExecuteNonQueryAsync() > 0;
    }
}
