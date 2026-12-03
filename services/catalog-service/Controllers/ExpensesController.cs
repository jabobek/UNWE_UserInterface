using CatalogService.Data;
using CatalogService.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace CatalogService.Controllers;

[ApiController]
[Route("api/catalog/expenses")]
[Authorize]
public sealed class ExpensesController : ControllerBase
{
    private readonly CatalogRepository _repo;

    public ExpensesController(CatalogRepository repo)
    {
        _repo = repo;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ExpenseDto>>> GetExpenses()
    {
        return Ok(await _repo.GetExpensesAsync());
    }

    [HttpGet("{id:decimal}")]
    public async Task<ActionResult<ExpenseDto>> GetExpense(decimal id)
    {
        ExpenseDto? item = await _repo.GetExpenseByIdAsync(id);
        return item is null ? NotFound() : Ok(item);
    }

    [Authorize(Roles = "Administrator")]
    [HttpPost]
    public async Task<ActionResult<ExpenseDto>> CreateExpense([FromBody] SaveExpenseRequest request)
    {
        try
        {
            decimal newId = await _repo.CreateExpenseAsync(request);
            ExpenseDto created = (await _repo.GetExpenseByIdAsync(newId))!;
            return CreatedAtAction(nameof(GetExpense), new { id = newId }, created);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627 or 50000)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{id:decimal}")]
    public async Task<ActionResult<ExpenseDto>> UpdateExpense(decimal id, [FromBody] SaveExpenseRequest request)
    {
        try
        {
            bool updated = await _repo.UpdateExpenseAsync(id, request);
            if (!updated) return NotFound();
            return Ok(await _repo.GetExpenseByIdAsync(id));
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return Conflict(new { message = "An expense with this name already exists." });
        }
    }

    [Authorize(Roles = "Administrator")]
    [HttpDelete("{id:decimal}")]
    public async Task<IActionResult> DeleteExpense(decimal id)
    {
        if (await _repo.IsExpenseUsedAsync(id))
        {
            return Conflict(new { message = "Cannot delete an expense that is already used by a product." });
        }

        bool deleted = await _repo.DeleteExpenseAsync(id);
        return deleted ? NoContent() : NotFound();
    }
}
