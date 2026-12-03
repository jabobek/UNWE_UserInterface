using CatalogService.Data;
using CatalogService.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace CatalogService.Controllers;

[ApiController]
[Route("api/catalog/products")]
[Authorize]
public sealed class ProductsController : ControllerBase
{
    private readonly CatalogRepository _repo;

    public ProductsController(CatalogRepository repo)
    {
        _repo = repo;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetProducts()
    {
        return Ok(await _repo.GetProductsAsync());
    }

    [HttpGet("{id:decimal}")]
    public async Task<ActionResult<ProductDto>> GetProduct(decimal id)
    {
        ProductDto? item = await _repo.GetProductByIdAsync(id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<ProductDto>> CreateProduct([FromBody] SaveProductRequest request)
    {
        try
        {
            decimal newId = await _repo.CreateProductAsync(request);
            ProductDto created = (await _repo.GetProductByIdAsync(newId))!;
            return CreatedAtAction(nameof(GetProduct), new { id = newId }, created);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627 or 50000)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("{id:decimal}")]
    public async Task<ActionResult<ProductDto>> UpdateProduct(decimal id, [FromBody] SaveProductRequest request)
    {
        try
        {
            bool updated = await _repo.UpdateProductAsync(id, request);
            if (!updated) return NotFound();
            return Ok(await _repo.GetProductByIdAsync(id));
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return Conflict(new { message = "A product with this name already exists." });
        }
    }

    [HttpDelete("{id:decimal}")]
    public async Task<IActionResult> DeleteProduct(decimal id)
    {
        bool deleted = await _repo.DeleteProductAsync(id);
        return deleted ? NoContent() : NotFound();
    }
}
