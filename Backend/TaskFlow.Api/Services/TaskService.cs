using TaskFlow.Api.Common;
using TaskFlow.Api.DTOs;
using TaskFlow.Api.Entities;
using TaskFlow.Api.Repositories.Interfaces;
using TaskFlow.Api.Services.Interfaces;

namespace TaskFlow.Api.Services;

public class TaskService(ITaskRepository tasks, AppClock clock) : ITaskService
{
    public async Task<PagedResponse<TaskResponse>> SearchAsync(int userId, TaskQuery query, CancellationToken ct)
    {
        var (items, total) = await tasks.SearchAsync(userId, query, ct);
        return new(items.Select(ToResponse).ToList(), query.Page, query.PageSize, total);
    }

    public async Task<TaskResponse> GetAsync(int userId, int id, CancellationToken ct) =>
        ToResponse(await FindAsync(userId, id, ct));

    public async Task<TaskResponse> CreateAsync(int userId, TaskRequest request, CancellationToken ct)
    {
        var task = new TaskItem { UserId = userId, CreatedAt = clock.UtcNow };
        Apply(task, request);
        await tasks.AddAsync(task, ct);
        return ToResponse(task);
    }

    public async Task<TaskResponse> UpdateAsync(int userId, int id, TaskRequest request, CancellationToken ct)
    {
        var task = await FindAsync(userId, id, ct);
        Apply(task, request);
        await tasks.SaveChangesAsync(ct);
        return ToResponse(task);
    }

    public async Task<TaskResponse> ChangeStatusAsync(int userId, int id, TaskItemStatus status, CancellationToken ct)
    {
        var task = await FindAsync(userId, id, ct);
        SetStatus(task, status);
        task.UpdatedAt = clock.UtcNow;
        await tasks.SaveChangesAsync(ct);
        return ToResponse(task);
    }

    public async Task DeleteAsync(int userId, int id, CancellationToken ct) =>
        await tasks.RemoveAsync(await FindAsync(userId, id, ct), ct);

    private async Task<TaskItem> FindAsync(int userId, int id, CancellationToken ct) =>
        await tasks.GetAsync(userId, id, ct) ?? throw AppException.NotFound("Không tìm thấy công việc.");

    private void Apply(TaskItem task, TaskRequest request)
    {
        task.Title = request.Title!.Trim();
        task.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        task.Priority = request.Priority;
        task.DueDate = request.DueDate;
        SetStatus(task, request.Status);
        task.UpdatedAt = clock.UtcNow;
    }

    private void SetStatus(TaskItem task, TaskItemStatus status)
    {
        task.Status = status;
        // Giữ thời điểm hoàn thành đầu tiên, xóa nếu mở lại
        task.CompletedAt = status == TaskItemStatus.Done ? task.CompletedAt ?? clock.UtcNow : null;
    }

    private TaskResponse ToResponse(TaskItem t) => new(
        t.Id, t.Title, t.Description, t.Status, t.Priority, t.DueDate,
        t.Status != TaskItemStatus.Done && t.DueDate < clock.Today,
        t.CompletedAt);
}
