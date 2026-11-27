using bill_of_materials_backend_restapi.Data;
using bill_of_materials_backend_restapi.Models;
using Microsoft.AspNetCore.Mvc;

namespace bill_of_materials_backend_restapi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class PriceListsController : ControllerBase
{
    private readonly IPriceListData _data;

    public PriceListsController(IPriceListData data)
    {
        _data = data;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<PriceList>>> GetPriceLists()
    {
        return Ok(await _data.GetPriceListsAsync());
    }

    [HttpGet("material/{materialId}")]
    public async Task<ActionResult<IEnumerable<PriceList>>> GetByMaterial(decimal materialId)
    {
        return Ok(await _data.GetPriceListsByMaterialIdAsync(materialId));
    }

    [HttpPost]
    public async Task<ActionResult> CreatePriceList(PriceList priceList)
    {
        await _data.InsertPriceListAsync(priceList);
        return Ok(priceList);
    }

    [HttpDelete("{materialId}/{priceDate}/{pricePrice}")]
    public async Task<ActionResult> DeletePriceList(decimal materialId, DateTime priceDate, decimal pricePrice)
    {
        await _data.DeletePriceListAsync(materialId, priceDate, pricePrice);
        return NoContent();
    }
}