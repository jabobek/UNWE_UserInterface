using bill_of_materials_backend_restapi.Models;

namespace bill_of_materials_backend_restapi.Data;

public interface IMaterialData
{
    Task<IEnumerable<Material>> GetMaterialsAsync();
    Task<Material?> GetMaterialByIdAsync(decimal id);
    Task<bool> IsMaterialUsedInBomAsync(decimal id);
    Task InsertMaterialAsync(Material material);
    Task UpdateMaterialAsync(Material material);
    Task DeleteMaterialAsync(decimal id);
}