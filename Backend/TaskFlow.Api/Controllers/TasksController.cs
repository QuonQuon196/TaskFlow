using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.DTOs;
using TaskFlow.Api.Extensions;
using TaskFlow.Api.Services.Interfaces;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/tasks")]
public class TasksController(ITaskService tasks) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<TaskResponse>>> Search(
        [FromQuery] TaskQuery query, CancellationToken ct) =>
        await tasks.SearchAsync(User.GetUserId(), query, ct);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TaskResponse>> Get(int id, CancellationToken ct) =>
        await tasks.GetAsync(User.GetUserId(), id, ct);

    [HttpPost]
    public async Task<ActionResult<TaskResponse>> Create(TaskRequest request, CancellationToken ct)
    {
        var created = await tasks.CreateAsync(User.GetUserId(), request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TaskResponse>> Update(int id, TaskRequest request, CancellationToken ct) =>
        await tasks.UpdateAsync(User.GetUserId(), id, request, ct);

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<TaskResponse>> ChangeStatus(int id, TaskStatusRequest request, CancellationToken ct) =>
        await tasks.ChangeStatusAsync(User.GetUserId(), id, request.Status!.Value, ct);

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await tasks.DeleteAsync(User.GetUserId(), id, ct);
        return NoContent();
    }
}
