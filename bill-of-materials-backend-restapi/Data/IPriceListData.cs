using bill_of_materials_backend_restapi.Models;

namespace bill_of_materials_backend_restapi.Data;

public interface IPriceListData
{
    Task<IEnumerable<PriceList>> GetPriceListsAsync();
    Task<IEnumerable<PriceList>> GetPriceListsByMaterialIdAsync(decimal materialId);
    Task InsertPriceListAsync(PriceList priceList);
    Task DeletePriceListAsync(decimal materialId, DateTime priceDate, decimal pricePrice);
}