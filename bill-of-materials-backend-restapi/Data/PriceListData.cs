using bill_of_materials_backend_restapi.DbAccess;
using bill_of_materials_backend_restapi.Models;
using Microsoft.Data.SqlClient;

namespace bill_of_materials_backend_restapi.Data;

public class PriceListData : IPriceListData
{
    private readonly ISqlDataAccess _db;

    public PriceListData(ISqlDataAccess db)
    {
        _db = db;
    }

    private static PriceList MapPriceList(SqlDataReader reader) => new()
    {
        MaterialId = reader.GetDecimal(reader.GetOrdinal("MATERIAL_ID")),
        PriceDate = reader.GetDateTime(reader.GetOrdinal("PRICE_DATE")),
        PricePrice = reader.GetDecimal(reader.GetOrdinal("PRICE_PRICE"))
    };

    public Task<IEnumerable<PriceList>> GetPriceListsAsync()
    {
        const string sql = "SELECT MATERIAL_ID, PRICE_DATE, PRICE_PRICE FROM PRICE_LIST ORDER BY PRICE_DATE DESC";
        return _db.LoadDataAsync(sql, MapPriceList);
    }

    public Task<IEnumerable<PriceList>> GetPriceListsByMaterialIdAsync(decimal materialId)
    {
        const string sql = "SELECT MATERIAL_ID, PRICE_DATE, PRICE_PRICE FROM PRICE_LIST WHERE MATERIAL_ID = @MaterialId ORDER BY PRICE_DATE DESC";
        return _db.LoadDataAsync(sql, MapPriceList, new SqlParameter("@MaterialId", materialId));
    }

    public Task InsertPriceListAsync(PriceList priceList)
    {
        const string sql = @"INSERT INTO PRICE_LIST (MATERIAL_ID, PRICE_DATE, PRICE_PRICE)
                             VALUES (@MaterialId, @PriceDate, @PricePrice)";
        return _db.SaveDataAsync(sql,
            new SqlParameter("@MaterialId", priceList.MaterialId),
            new SqlParameter("@PriceDate", priceList.PriceDate.Date),
            new SqlParameter("@PricePrice", priceList.PricePrice));
    }

    public Task DeletePriceListAsync(decimal materialId, DateTime priceDate, decimal pricePrice)
    {
        const string sql = @"DELETE FROM PRICE_LIST
                             WHERE MATERIAL_ID = @MaterialId AND PRICE_DATE = @PriceDate AND PRICE_PRICE = @PricePrice";
        return _db.SaveDataAsync(sql,
            new SqlParameter("@MaterialId", materialId),
            new SqlParameter("@PriceDate", priceDate.Date),
            new SqlParameter("@PricePrice", pricePrice));
    }
}