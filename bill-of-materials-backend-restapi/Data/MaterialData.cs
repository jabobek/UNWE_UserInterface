using bill_of_materials_backend_restapi.DbAccess;
using bill_of_materials_backend_restapi.Models;
using Microsoft.Data.SqlClient;

namespace bill_of_materials_backend_restapi.Data;

public class MaterialData : IMaterialData
{
    private readonly ISqlDataAccess _db;

    public MaterialData(ISqlDataAccess db)
    {
        _db = db;
    }

    private static Material MapMaterial(SqlDataReader reader) => new()
    {
        MaterialId = reader.GetDecimal(reader.GetOrdinal("MATERIAL_ID")),
        MaterialName = reader.GetString(reader.GetOrdinal("MATERIAL_NAME")),
        MaterialDescription = reader.IsDBNull(reader.GetOrdinal("MATERIAL_DESCRIPTION"))
            ? null
            : reader.GetString(reader.GetOrdinal("MATERIAL_DESCRIPTION")),
        MaterialMeasure = reader.IsDBNull(reader.GetOrdinal("MATERIAL_MEASURE"))
            ? null
            : reader.GetString(reader.GetOrdinal("MATERIAL_MEASURE")),
        LatestPrice = reader.IsDBNull(reader.GetOrdinal("LATEST_PRICE"))
            ? null
            : reader.GetDecimal(reader.GetOrdinal("LATEST_PRICE")),
        IsUsedInBom = reader.GetInt32(reader.GetOrdinal("IS_USED_IN_BOM")) == 1
    };

    public Task<IEnumerable<Material>> GetMaterialsAsync()
    {
        const string sql = @"
            SELECT 
                m.MATERIAL_ID,
                m.MATERIAL_NAME,
                m.MATERIAL_DESCRIPTION,
                m.MATERIAL_MEASURE,
                (SELECT TOP 1 p.PRICE_PRICE 
                 FROM PRICE_LIST p 
                 WHERE p.MATERIAL_ID = m.MATERIAL_ID 
                 ORDER BY p.PRICE_DATE DESC) AS LATEST_PRICE,
                CASE WHEN EXISTS (SELECT 1 FROM BOM b WHERE b.MATERIAL_ID = m.MATERIAL_ID) 
                     THEN 1 ELSE 0 END AS IS_USED_IN_BOM
            FROM MATERIALS m";
        return _db.LoadDataAsync(sql, MapMaterial);
    }

    public async Task<Material?> GetMaterialByIdAsync(decimal id)
    {
        const string sql = @"
            SELECT 
                m.MATERIAL_ID,
                m.MATERIAL_NAME,
                m.MATERIAL_DESCRIPTION,
                m.MATERIAL_MEASURE,
                (SELECT TOP 1 p.PRICE_PRICE 
                 FROM PRICE_LIST p 
                 WHERE p.MATERIAL_ID = m.MATERIAL_ID 
                 ORDER BY p.PRICE_DATE DESC) AS LATEST_PRICE,
                CASE WHEN EXISTS (SELECT 1 FROM BOM b WHERE b.MATERIAL_ID = m.MATERIAL_ID) 
                     THEN 1 ELSE 0 END AS IS_USED_IN_BOM
            FROM MATERIALS m
            WHERE m.MATERIAL_ID = @Id";
        var items = await _db.LoadDataAsync(sql, MapMaterial, new SqlParameter("@Id", id));
        return items.FirstOrDefault();
    }

    public async Task<bool> IsMaterialUsedInBomAsync(decimal id)
    {
        const string sql = "SELECT COUNT(1) AS CNT FROM BOM WHERE MATERIAL_ID = @Id";
        var counts = await _db.LoadDataAsync(
            sql,
            reader => reader.GetInt32(reader.GetOrdinal("CNT")),
            new SqlParameter("@Id", id));
        return counts.FirstOrDefault() > 0;
    }

    public Task InsertMaterialAsync(Material material)
    {
        const string sql = @"INSERT INTO MATERIALS (MATERIAL_ID, MATERIAL_NAME, MATERIAL_DESCRIPTION, MATERIAL_MEASURE)
                             VALUES (@Id, @Name, @Description, @Measure)";
        return _db.SaveDataAsync(sql,
            new SqlParameter("@Id", material.MaterialId),
            new SqlParameter("@Name", material.MaterialName),
            new SqlParameter("@Description", (object?)material.MaterialDescription ?? DBNull.Value),
            new SqlParameter("@Measure", (object?)material.MaterialMeasure ?? DBNull.Value));
    }

    public async Task UpdateMaterialAsync(Material material)
    {
        if (await IsMaterialUsedInBomAsync(material.MaterialId))
        {
            throw new InvalidOperationException("Cannot edit a material that is already used in a BOM.");
        }

        const string sql = @"UPDATE MATERIALS
                             SET MATERIAL_NAME = @Name,
                                 MATERIAL_DESCRIPTION = @Description,
                                 MATERIAL_MEASURE = @Measure
                             WHERE MATERIAL_ID = @Id";
        await _db.SaveDataAsync(sql,
            new SqlParameter("@Id", material.MaterialId),
            new SqlParameter("@Name", material.MaterialName),
            new SqlParameter("@Description", (object?)material.MaterialDescription ?? DBNull.Value),
            new SqlParameter("@Measure", (object?)material.MaterialMeasure ?? DBNull.Value));
    }

    public async Task DeleteMaterialAsync(decimal id)
    {
        if (await IsMaterialUsedInBomAsync(id))
        {
            throw new InvalidOperationException("Cannot delete a material that is already used in a BOM.");
        }

        const string sql = "DELETE FROM MATERIALS WHERE MATERIAL_ID = @Id";
        await _db.SaveDataAsync(sql, new SqlParameter("@Id", id));
    }
}