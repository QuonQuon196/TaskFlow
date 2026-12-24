using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.DTOs;
using TaskFlow.Api.Extensions;
using TaskFlow.Api.Services.Interfaces;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/transactions")]
public class TransactionsController(ITransactionService transactions) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<TransactionResponse>>> Search(
        [FromQuery] TransactionQuery query, CancellationToken ct) =>
        await transactions.SearchAsync(User.GetUserId(), query, ct);

    [HttpGet("summary")]
    public async Task<ActionResult<SummaryResponse>> Summary([FromQuery] string? month, CancellationToken ct) =>
        await transactions.GetSummaryAsync(User.GetUserId(), month, ct);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TransactionResponse>> Get(int id, CancellationToken ct) =>
        await transactions.GetAsync(User.GetUserId(), id, ct);

    [HttpPost]
    public async Task<ActionResult<TransactionResponse>> Create(TransactionRequest request, CancellationToken ct)
    {
        var created = await transactions.CreateAsync(User.GetUserId(), request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TransactionResponse>> Update(
        int id, TransactionRequest request, CancellationToken ct) =>
        await transactions.UpdateAsync(User.GetUserId(), id, request, ct);

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await transactions.DeleteAsync(User.GetUserId(), id, ct);
        return NoContent();
    }
}
