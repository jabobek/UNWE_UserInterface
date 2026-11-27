using bill_of_materials_backend_restapi.Data;
using bill_of_materials_backend_restapi.Models;
using Microsoft.AspNetCore.Mvc;

namespace bill_of_materials_backend_restapi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ProductsController : ControllerBase
{
    private readonly IProductData _data;

    public ProductsController(IProductData data)
    {
        _data = data;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Product>>> GetProducts()
    {
        return Ok(await _data.GetProductsAsync());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Product>> GetProduct(decimal id)
    {
        var item = await _data.GetProductByIdAsync(id);
        if (item == null) return NotFound();
        return Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult> CreateProduct(Product product)
    {
        await _data.InsertProductAsync(product);
        return CreatedAtAction(nameof(GetProduct), new { id = product.ProductId }, product);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult> UpdateProduct(decimal id, Product product)
    {
        if (id != product.ProductId) return BadRequest();
        await _data.UpdateProductAsync(product);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> DeleteProduct(decimal id)
    {
        await _data.DeleteProductAsync(id);
        return NoContent();
    }

    [HttpGet("{id}/breakdown")]
    public async Task<ActionResult<ProductBreakdown>> GetProductBreakdown(decimal id)
    {
        var breakdown = await _data.GetProductBreakdownAsync(id);
        if (breakdown == null) return NotFound();
        return Ok(breakdown);
    }
}