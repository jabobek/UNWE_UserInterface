using bill_of_materials_backend_restapi.Data;
using bill_of_materials_backend_restapi.Models;
using Microsoft.AspNetCore.Mvc;

namespace bill_of_materials_backend_restapi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class BomsController : ControllerBase
{
    private readonly IBomData _data;

    public BomsController(IBomData data)
    {
        _data = data;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Bom>>> GetBoms()
    {
        return Ok(await _data.GetBomsAsync());
    }

    [HttpGet("product/{productId}")]
    public async Task<ActionResult<IEnumerable<Bom>>> GetBomsByProduct(decimal productId)
    {
        return Ok(await _data.GetBomsByProductIdAsync(productId));
    }

    [HttpPost]
    public async Task<ActionResult> CreateBom(Bom bom)
    {
        await _data.InsertBomAsync(bom);
        return Ok(bom);
    }

    [HttpPut("{productId}/{materialId}")]
    public async Task<ActionResult> UpdateBom(decimal productId, decimal materialId, Bom bom)
    {
        if (productId != bom.ProductId || materialId != bom.MaterialId) return BadRequest();
        await _data.UpdateBomAsync(bom);
        return NoContent();
    }

    [HttpDelete("{productId}/{materialId}")]
    public async Task<ActionResult> DeleteBom(decimal productId, decimal materialId)
    {
        await _data.DeleteBomAsync(productId, materialId);
        return NoContent();
    }
}