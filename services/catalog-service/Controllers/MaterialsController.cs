using CatalogService.Data;
using CatalogService.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace CatalogService.Controllers;

[ApiController]
[Route("api/catalog/materials")]
[Authorize]
public sealed class MaterialsController : ControllerBase
{
    private readonly CatalogRepository _repo;

    public MaterialsController(CatalogRepository repo)
    {
        _repo = repo;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<MaterialDto>>> GetMaterials()
    {
        return Ok(await _repo.GetMaterialsAsync());
    }

    [HttpGet("{id:decimal}")]
    public async Task<ActionResult<MaterialDto>> GetMaterial(decimal id)
    {
        MaterialDto? item = await _repo.GetMaterialByIdAsync(id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<MaterialDto>> CreateMaterial([FromBody] CreateMaterialRequest request)
    {
        try
        {
            decimal newId = await _repo.CreateMaterialWithPriceAsync(request);
            MaterialDto created = (await _repo.GetMaterialByIdAsync(newId))!;
            return CreatedAtAction(nameof(GetMaterial), new { id = newId }, created);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627 or 50000)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{id:decimal}")]
    public async Task<ActionResult<MaterialDto>> UpdateMaterial(decimal id, [FromBody] UpdateMaterialRequest request)
    {
        if (await _repo.IsMaterialUsedInBomAsync(id))
        {
            return Conflict(new { message = "Cannot edit a material that is already used in a BOM." });
        }

        try
        {
            bool updated = await _repo.UpdateMaterialAsync(id, request);
            if (!updated) return NotFound();
            return Ok(await _repo.GetMaterialByIdAsync(id));
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return Conflict(new { message = "A material with this name already exists." });
        }
    }

    [Authorize(Roles = "Administrator")]
    [HttpDelete("{id:decimal}")]
    public async Task<IActionResult> DeleteMaterial(decimal id)
    {
        if (await _repo.IsMaterialUsedInBomAsync(id))
        {
            return Conflict(new { message = "Cannot delete a material that is already used in a BOM." });
        }

        if (await _repo.IsMaterialReferencedByModelAsync(id))
        {
            return Conflict(new { message = "Cannot delete a material referenced as a default material by a 3D model." });
        }

        bool deleted = await _repo.DeleteMaterialAsync(id);
        return deleted ? NoContent() : NotFound();
    }
}
