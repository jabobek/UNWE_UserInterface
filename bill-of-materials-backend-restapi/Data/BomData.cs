using bill_of_materials_backend_restapi.DbAccess;
using bill_of_materials_backend_restapi.Models;
using Microsoft.Data.SqlClient;

namespace bill_of_materials_backend_restapi.Data;

public class BomData : IBomData
{
    private readonly ISqlDataAccess _db;

    public BomData(ISqlDataAccess db)
    {
        _db = db;
    }

    private static Bom MapBom(SqlDataReader reader) => new()
    {
        ProductId = reader.GetDecimal(reader.GetOrdinal("PRODUCT_ID")),
        MaterialId = reader.GetDecimal(reader.GetOrdinal("MATERIAL_ID")),
        BomQty = reader.GetDecimal(reader.GetOrdinal("BOM_QTY"))
    };

    public Task<IEnumerable<Bom>> GetBomsAsync()
    {
        const string sql = "SELECT PRODUCT_ID, MATERIAL_ID, BOM_QTY FROM BOM";
        return _db.LoadDataAsync(sql, MapBom);
    }

    public Task<IEnumerable<Bom>> GetBomsByProductIdAsync(decimal productId)
    {
        const string sql = "SELECT PRODUCT_ID, MATERIAL_ID, BOM_QTY FROM BOM WHERE PRODUCT_ID = @ProductId";
        return _db.LoadDataAsync(sql, MapBom, new SqlParameter("@ProductId", productId));
    }

    public Task InsertBomAsync(Bom bom)
    {
        const string sql = @"INSERT INTO BOM (PRODUCT_ID, MATERIAL_ID, BOM_QTY)
                             VALUES (@ProductId, @MaterialId, @BomQty)";
        return _db.SaveDataAsync(sql,
            new SqlParameter("@ProductId", bom.ProductId),
            new SqlParameter("@MaterialId", bom.MaterialId),
            new SqlParameter("@BomQty", bom.BomQty));
    }

    public Task UpdateBomAsync(Bom bom)
    {
        const string sql = @"UPDATE BOM
                             SET BOM_QTY = @BomQty
                             WHERE PRODUCT_ID = @ProductId AND MATERIAL_ID = @MaterialId";
        return _db.SaveDataAsync(sql,
            new SqlParameter("@ProductId", bom.ProductId),
            new SqlParameter("@MaterialId", bom.MaterialId),
            new SqlParameter("@BomQty", bom.BomQty));
    }

    public Task DeleteBomAsync(decimal productId, decimal materialId)
    {
        const string sql = "DELETE FROM BOM WHERE PRODUCT_ID = @ProductId AND MATERIAL_ID = @MaterialId";
        return _db.SaveDataAsync(sql,
            new SqlParameter("@ProductId", productId),
            new SqlParameter("@MaterialId", materialId));
    }
}