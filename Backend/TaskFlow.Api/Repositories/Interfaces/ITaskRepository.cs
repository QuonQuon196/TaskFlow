using TaskFlow.Api.DTOs;
using TaskFlow.Api.Entities;

namespace TaskFlow.Api.Repositories.Interfaces;

public interface ITaskRepository
{
    Task<(List<TaskItem> Items, int Total)> SearchAsync(int userId, TaskQuery query, CancellationToken ct);
    Task<TaskItem?> GetAsync(int userId, int id, CancellationToken ct);
    Task<int> CountCompletedAsync(int userId, CancellationToken ct);
    Task<int> CountOverdueAsync(int userId, DateOnly today, CancellationToken ct);
    Task AddAsync(TaskItem task, CancellationToken ct);
    Task RemoveAsync(TaskItem task, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
