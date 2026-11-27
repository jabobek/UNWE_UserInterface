using bill_of_materials_backend_restapi.Data;
using bill_of_materials_backend_restapi.Models;
using Microsoft.AspNetCore.Mvc;

namespace bill_of_materials_backend_restapi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ExpensesController : ControllerBase
{
    private readonly IExpenseData _data;

    public ExpensesController(IExpenseData data)
    {
        _data = data;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Expense>>> GetExpenses()
    {
        return Ok(await _data.GetExpensesAsync());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Expense>> GetExpense(decimal id)
    {
        var item = await _data.GetExpenseByIdAsync(id);
        if (item == null) return NotFound();
        return Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult> CreateExpense(Expense expense)
    {
        await _data.InsertExpenseAsync(expense);
        return CreatedAtAction(nameof(GetExpense), new { id = expense.ExpenseId }, expense);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult> UpdateExpense(decimal id, Expense expense)
    {
        if (id != expense.ExpenseId) return BadRequest();
        await _data.UpdateExpenseAsync(expense);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> DeleteExpense(decimal id)
    {
        await _data.DeleteExpenseAsync(id);
        return NoContent();
    }
}