using bill_of_materials_backend_restapi.Models;

namespace bill_of_materials_backend_restapi.Data;

public interface IProductData
{
    Task<IEnumerable<Product>> GetProductsAsync();
    Task<Product?> GetProductByIdAsync(decimal id);
    Task<ProductBreakdown?> GetProductBreakdownAsync(decimal id);
    Task InsertProductAsync(Product product);
    Task UpdateProductAsync(Product product);
    Task DeleteProductAsync(decimal id);
}