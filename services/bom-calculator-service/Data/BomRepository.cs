using System.Data;
using BomCalculatorService.Models;
using Microsoft.Data.SqlClient;

namespace BomCalculatorService.Data;

public sealed class BomRepository : IBomRepository
{
    private readonly string _connectionString;

    public BomRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Missing DefaultConnection string.");
    }

    public async Task<ProductCostBreakdownDto?> GetProductBreakdownAsync(decimal productId, DateTime? asOfDate, int quantity)
    {
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand("dbo.usp_GetProductCost", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@ProductID", productId);
        cmd.Parameters.AddWithValue("@AsOfDate", (object?)asOfDate?.Date ?? DBNull.Value);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();

        var materials = new List<BomMaterialLineDto>();
        while (await reader.ReadAsync())
        {
            materials.Add(new BomMaterialLineDto
            {
                MaterialId = reader.GetDecimal(reader.GetOrdinal("MATERIAL_ID")),
                MaterialName = reader.GetString(reader.GetOrdinal("MATERIAL_NAME")),
                MaterialMeasure = reader.IsDBNull(reader.GetOrdinal("MATERIAL_MEASURE"))
                    ? null
                    : reader.GetString(reader.GetOrdinal("MATERIAL_MEASURE")),
                BomQty = reader.GetDecimal(reader.GetOrdinal("BOM_QTY")),
                UnitPrice = reader.IsDBNull(reader.GetOrdinal("UNIT_PRICE"))
                    ? 0m
                    : reader.GetDecimal(reader.GetOrdinal("UNIT_PRICE")),
                EffectivePriceDate = reader.IsDBNull(reader.GetOrdinal("EFFECTIVE_PRICE_DATE"))
                    ? null
                    : reader.GetDateTime(reader.GetOrdinal("EFFECTIVE_PRICE_DATE")),
                LineMaterialCost = reader.GetDecimal(reader.GetOrdinal("LINE_MATERIAL_COST"))
            });
        }

        var expenses = new List<BomExpenseLineDto>();
        if (await reader.NextResultAsync())
        {
            while (await reader.ReadAsync())
            {
                expenses.Add(new BomExpenseLineDto
                {
                    ExpenseId = reader.GetDecimal(reader.GetOrdinal("EXPENCE_ID")),
                    ExpenseName = reader.GetString(reader.GetOrdinal("EXPENCE_NAME")),
                    ExpenseValue = reader.GetDecimal(reader.GetOrdinal("EXPRENCE_VALUE"))
                });
            }
        }

        if (!await reader.NextResultAsync() || !await reader.ReadAsync())
        {
            return null;
        }

        decimal unitMaterialCost = reader.GetDecimal(reader.GetOrdinal("TOTAL_MATERIAL_COST"));
        decimal totalOtherExpenses = reader.GetDecimal(reader.GetOrdinal("TOTAL_OTHER_EXPENSES"));
        decimal totalMaterialCost = Math.Round(unitMaterialCost * quantity, 2);
        decimal grandTotalCost = Math.Round(totalMaterialCost + totalOtherExpenses, 2);
        decimal unitTotalCost = Math.Round(grandTotalCost / quantity, 2);

        return new ProductCostBreakdownDto
        {
            ProductId = reader.GetDecimal(reader.GetOrdinal("PRODUCT_ID")),
            ProductName = reader.GetString(reader.GetOrdinal("PRODUCT_NAME")),
            CalculationDate = reader.GetDateTime(reader.GetOrdinal("CALCULATION_DATE")),
            Quantity = quantity,
            Materials = materials,
            Expenses = expenses,
            UnitMaterialCost = unitMaterialCost,
            TotalMaterialCost = totalMaterialCost,
            TotalOtherExpenses = totalOtherExpenses,
            GrandTotalCost = grandTotalCost,
            UnitTotalCost = unitTotalCost
        };
    }

    public async Task UpsertBomItemAsync(decimal productId, decimal materialId, decimal quantity)
    {
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand("dbo.usp_UpsertBOMItem", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@ProductID", productId);
        cmd.Parameters.AddWithValue("@MaterialID", materialId);
        cmd.Parameters.AddWithValue("@Quantity", quantity);

        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task UpsertProductExpenseAsync(decimal productId, decimal expenseId, decimal expenseValue)
    {
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand("dbo.usp_UpsertProductExpense", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@ProductID", productId);
        cmd.Parameters.AddWithValue("@ExpenseID", expenseId);
        cmd.Parameters.AddWithValue("@ExpenseValue", expenseValue);

        await conn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<(int OwnerUserId, string Name, decimal VolumeCm3, bool IsPublic)?> GetModelGeometryForCalcAsync(int modelId)
    {
        const string sql = @"
            SELECT OWNER_USER_ID, NAME, VOLUME_CM3, IS_PUBLIC
            FROM dbo.MODELS_3D
            WHERE MODEL_ID = @ModelId";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@ModelId", modelId);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;

        return (
            reader.GetInt32(reader.GetOrdinal("OWNER_USER_ID")),
            reader.GetString(reader.GetOrdinal("NAME")),
            reader.GetDecimal(reader.GetOrdinal("VOLUME_CM3")),
            reader.GetBoolean(reader.GetOrdinal("IS_PUBLIC"))
        );
    }

    public async Task<(decimal MaterialId, string MaterialName, string? MaterialMeasure, decimal Density, decimal LatestPrice, DateTime? PriceDate)?>
        GetMaterialPricingAsync(decimal materialId, DateTime asOfDate)
    {
        const string sql = @"
            SELECT
                m.MATERIAL_ID,
                m.MATERIAL_NAME,
                m.MATERIAL_MEASURE,
                ISNULL(m.MATERIAL_DENSITY, 1.0) AS MATERIAL_DENSITY,
                lp.PRICE_PRICE,
                lp.PRICE_DATE
            FROM dbo.MATERIALS m
            OUTER APPLY (
                SELECT TOP 1 p.PRICE_PRICE, p.PRICE_DATE
                FROM dbo.PRICE_LIST p
                WHERE p.MATERIAL_ID = m.MATERIAL_ID
                  AND p.PRICE_DATE <= @AsOfDate
                ORDER BY p.PRICE_DATE DESC, p.PRICE_PRICE DESC
            ) lp
            WHERE m.MATERIAL_ID = @MaterialId";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@MaterialId", materialId);
        cmd.Parameters.AddWithValue("@AsOfDate", asOfDate.Date);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;

        return (
            reader.GetDecimal(reader.GetOrdinal("MATERIAL_ID")),
            reader.GetString(reader.GetOrdinal("MATERIAL_NAME")),
            reader.IsDBNull(reader.GetOrdinal("MATERIAL_MEASURE")) ? null : reader.GetString(reader.GetOrdinal("MATERIAL_MEASURE")),
            reader.GetDecimal(reader.GetOrdinal("MATERIAL_DENSITY")),
            reader.IsDBNull(reader.GetOrdinal("PRICE_PRICE")) ? 0m : reader.GetDecimal(reader.GetOrdinal("PRICE_PRICE")),
            reader.IsDBNull(reader.GetOrdinal("PRICE_DATE")) ? null : reader.GetDateTime(reader.GetOrdinal("PRICE_DATE"))
        );
    }

    public async Task<decimal> SaveModelAsProductAsync(
        int currentUserId,
        int modelId,
        bool isModelOwner,
        string productName,
        string? productDescription,
        decimal materialId,
        decimal bomQuantity,
        IEnumerable<UpsertProductExpenseRequest>? expenses)
    {
        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        try
        {
            decimal newProductId;
            await using (var addProd = new SqlCommand("dbo.usp_AddProduct", conn, (SqlTransaction)tx)
            {
                CommandType = CommandType.StoredProcedure
            })
            {
                addProd.Parameters.AddWithValue("@ProductName", productName.Trim());
                addProd.Parameters.AddWithValue("@ProductDescription", (object?)productDescription?.Trim() ?? DBNull.Value);
                var outId = new SqlParameter("@NewProductID", SqlDbType.Decimal)
                {
                    Precision = 18,
                    Scale = 0,
                    Direction = ParameterDirection.Output
                };
                addProd.Parameters.Add(outId);
                await addProd.ExecuteNonQueryAsync();
                newProductId = (decimal)outId.Value;
            }

            await using (var addBom = new SqlCommand("dbo.usp_UpsertBOMItem", conn, (SqlTransaction)tx)
            {
                CommandType = CommandType.StoredProcedure
            })
            {
                addBom.Parameters.AddWithValue("@ProductID", newProductId);
                addBom.Parameters.AddWithValue("@MaterialID", materialId);
                addBom.Parameters.AddWithValue("@Quantity", Math.Round(bomQuantity, 3));
                await addBom.ExecuteNonQueryAsync();
            }

            if (expenses is not null)
            {
                foreach (var exp in expenses.Where(e => e.ExpenseValue > 0))
                {
                    await using var addExp = new SqlCommand("dbo.usp_UpsertProductExpense", conn, (SqlTransaction)tx)
                    {
                        CommandType = CommandType.StoredProcedure
                    };
                    addExp.Parameters.AddWithValue("@ProductID", newProductId);
                    addExp.Parameters.AddWithValue("@ExpenseID", exp.ExpenseId);
                    addExp.Parameters.AddWithValue("@ExpenseValue", exp.ExpenseValue);
                    await addExp.ExecuteNonQueryAsync();
                }
            }

            if (isModelOwner)
            {
                const string linkSql = "UPDATE dbo.MODELS_3D SET LINKED_PRODUCT_ID = @ProductId WHERE MODEL_ID = @ModelId AND OWNER_USER_ID = @UserId";
                await using var linkCmd = new SqlCommand(linkSql, conn, (SqlTransaction)tx);
                linkCmd.Parameters.AddWithValue("@ProductId", newProductId);
                linkCmd.Parameters.AddWithValue("@ModelId", modelId);
                linkCmd.Parameters.AddWithValue("@UserId", currentUserId);
                await linkCmd.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
            return newProductId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
}
