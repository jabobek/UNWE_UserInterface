using bill_of_materials_backend_restapi.Data;
using bill_of_materials_backend_restapi.Models;
using Microsoft.AspNetCore.Mvc;

namespace bill_of_materials_backend_restapi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class MaterialController : ControllerBase
{
    private readonly IMaterialData _data;

    public MaterialController(IMaterialData data)
    {
        _data = data;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Material>>> GetMaterials()
    {
        return Ok(await _data.GetMaterialsAsync());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Material>> GetMaterial(decimal id)
    {
        var item = await _data.GetMaterialByIdAsync(id);
        if (item == null) return NotFound();
        return Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult> CreateMaterial(Material material)
    {
        await _data.InsertMaterialAsync(material);
        return CreatedAtAction(nameof(GetMaterial), new { id = material.MaterialId }, material);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult> UpdateMaterial(decimal id, Material material)
    {
        if (id != material.MaterialId) return BadRequest();

        try
        {
            await _data.UpdateMaterialAsync(material);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> DeleteMaterial(decimal id)
    {
        try
        {
            await _data.DeleteMaterialAsync(id);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}