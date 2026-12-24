using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.DTOs;
using TaskFlow.Api.Entities;
using TaskFlow.Api.Repositories.Interfaces;

namespace TaskFlow.Api.Repositories;

public class TaskRepository(AppDbContext db) : ITaskRepository
{
    public async Task<(List<TaskItem> Items, int Total)> SearchAsync(int userId, TaskQuery query, CancellationToken ct)
    {
        var tasks = db.Tasks.AsNoTracking().Where(x => x.UserId == userId);

        if (query.Status is { } status) tasks = tasks.Where(x => x.Status == status);
        if (query.Priority is { } priority) tasks = tasks.Where(x => x.Priority == priority);

        var keyword = query.Keyword?.Trim();
        if (!string.IsNullOrEmpty(keyword))
            tasks = tasks.Where(x => x.Title.Contains(keyword)
                || (x.Description != null && x.Description.Contains(keyword)));

        var total = await tasks.CountAsync(ct);
        var items = await tasks
            .OrderBy(x => x.DueDate == null)
            .ThenBy(x => x.DueDate)
            .ThenBy(x => x.Priority == TaskPriority.High ? 0 : x.Priority == TaskPriority.Medium ? 1 : 2)
            .ThenByDescending(x => x.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<TaskItem?> GetAsync(int userId, int id, CancellationToken ct) =>
        db.Tasks.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);

    public Task<int> CountCompletedAsync(int userId, CancellationToken ct) =>
        db.Tasks.CountAsync(x => x.UserId == userId && x.Status == TaskItemStatus.Done, ct);

    public Task<int> CountOverdueAsync(int userId, DateOnly today, CancellationToken ct) =>
        db.Tasks.CountAsync(x => x.UserId == userId && x.Status != TaskItemStatus.Done && x.DueDate < today, ct);

    public async Task AddAsync(TaskItem task, CancellationToken ct)
    {
        db.Tasks.Add(task);
        await db.SaveChangesAsync(ct);
    }

    public async Task RemoveAsync(TaskItem task, CancellationToken ct)
    {
        db.Tasks.Remove(task);
        await db.SaveChangesAsync(ct);
    }

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
