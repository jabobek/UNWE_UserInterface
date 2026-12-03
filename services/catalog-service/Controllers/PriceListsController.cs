using CatalogService.Data;
using CatalogService.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace CatalogService.Controllers;

[ApiController]
[Route("api/catalog/pricelists")]
[Authorize]
public sealed class PriceListsController : ControllerBase
{
    private readonly CatalogRepository _repo;

    public PriceListsController(CatalogRepository repo)
    {
        _repo = repo;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<PriceListDto>>> GetPriceLists([FromQuery] decimal? materialId = null)
    {
        return Ok(await _repo.GetPriceListsAsync(materialId));
    }

    [Authorize(Roles = "Administrator")]
    [HttpPost]
    public async Task<IActionResult> CreatePriceList([FromBody] CreatePriceListRequest request)
    {
        try
        {
            await _repo.CreatePriceListAsync(request);
            return Created(string.Empty, new
            {
                request.MaterialId,
                priceDate = request.PriceDate.Date,
                request.PricePrice
            });
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return Conflict(new { message = "This price entry already exists for the selected material and date." });
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return BadRequest(new { message = "Referenced material does not exist." });
        }
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut]
    public async Task<IActionResult> UpdatePriceList([FromBody] UpdatePriceListRequest request)
    {
        try
        {
            bool updated = await _repo.UpdatePriceListAsync(request);
            return updated ? NoContent() : NotFound();
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return Conflict(new { message = "A price entry with the target date and price already exists." });
        }
    }

    [Authorize(Roles = "Administrator")]
    [HttpDelete]
    public async Task<IActionResult> DeletePriceList(
        [FromQuery] decimal materialId,
        [FromQuery] DateTime priceDate,
        [FromQuery] decimal pricePrice)
    {
        bool deleted = await _repo.DeletePriceListAsync(materialId, priceDate, pricePrice);
        return deleted ? NoContent() : NotFound();
    }
}
