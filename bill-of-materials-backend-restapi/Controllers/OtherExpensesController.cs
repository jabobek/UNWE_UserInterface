using bill_of_materials_backend_restapi.Data;
using bill_of_materials_backend_restapi.Models;
using Microsoft.AspNetCore.Mvc;

namespace bill_of_materials_backend_restapi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class OtherExpensesController : ControllerBase
{
    private readonly IOtherExpenseData _data;

    public OtherExpensesController(IOtherExpenseData data)
    {
        _data = data;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<OtherExpense>>> GetOtherExpenses()
    {
        return Ok(await _data.GetOtherExpensesAsync());
    }

    [HttpGet("product/{productId}")]
    public async Task<ActionResult<IEnumerable<OtherExpense>>> GetByProduct(decimal productId)
    {
        return Ok(await _data.GetOtherExpensesByProductIdAsync(productId));
    }

    [HttpPost]
    public async Task<ActionResult> CreateOtherExpense(OtherExpense otherExpense)
    {
        await _data.InsertOtherExpenseAsync(otherExpense);
        return Ok(otherExpense);
    }

    [HttpPut("{productId}/{expenseId}")]
    public async Task<ActionResult> UpdateOtherExpense(decimal productId, decimal expenseId, OtherExpense otherExpense)
    {
        if (productId != otherExpense.ProductId || expenseId != otherExpense.ExpenseId) return BadRequest();
        await _data.UpdateOtherExpenseAsync(otherExpense);
        return NoContent();
    }

    [HttpDelete("{productId}/{expenseId}")]
    public async Task<ActionResult> DeleteOtherExpense(decimal productId, decimal expenseId)
    {
        await _data.DeleteOtherExpenseAsync(productId, expenseId);
        return NoContent();
    }
}