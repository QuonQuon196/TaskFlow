using TaskFlow.Api.DTOs;
using TaskFlow.Api.Entities;

namespace TaskFlow.Api.Services.Interfaces;

public interface IAuthService
{
    Task<UserResponse> RegisterAsync(RegisterRequest request, CancellationToken ct);
    Task<(UserResponse User, string Token, DateTime ExpiresAt)> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<UserResponse> GetCurrentAsync(int userId, CancellationToken ct);
}

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAt) Create(User user);
}

public interface ITaskService
{
    Task<PagedResponse<TaskResponse>> SearchAsync(int userId, TaskQuery query, CancellationToken ct);
    Task<TaskResponse> GetAsync(int userId, int id, CancellationToken ct);
    Task<TaskResponse> CreateAsync(int userId, TaskRequest request, CancellationToken ct);
    Task<TaskResponse> UpdateAsync(int userId, int id, TaskRequest request, CancellationToken ct);
    Task<TaskResponse> ChangeStatusAsync(int userId, int id, TaskItemStatus status, CancellationToken ct);
    Task DeleteAsync(int userId, int id, CancellationToken ct);
}

public interface ITransactionService
{
    Task<PagedResponse<TransactionResponse>> SearchAsync(int userId, TransactionQuery query, CancellationToken ct);
    Task<SummaryResponse> GetSummaryAsync(int userId, string? month, CancellationToken ct);
    Task<TransactionResponse> GetAsync(int userId, int id, CancellationToken ct);
    Task<TransactionResponse> CreateAsync(int userId, TransactionRequest request, CancellationToken ct);
    Task<TransactionResponse> UpdateAsync(int userId, int id, TransactionRequest request, CancellationToken ct);
    Task DeleteAsync(int userId, int id, CancellationToken ct);
}

public interface IDashboardService
{
    Task<DashboardResponse> GetAsync(int userId, string? month, CancellationToken ct);
}
