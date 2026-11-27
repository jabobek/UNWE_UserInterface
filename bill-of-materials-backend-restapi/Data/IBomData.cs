using bill_of_materials_backend_restapi.Models;

namespace bill_of_materials_backend_restapi.Data;

public interface IBomData
{
    Task<IEnumerable<Bom>> GetBomsAsync();
    Task<IEnumerable<Bom>> GetBomsByProductIdAsync(decimal productId);
    Task InsertBomAsync(Bom bom);
    Task UpdateBomAsync(Bom bom);
    Task DeleteBomAsync(decimal productId, decimal materialId);
}