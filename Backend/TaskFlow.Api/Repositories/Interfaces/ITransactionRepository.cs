using TaskFlow.Api.Common;
using TaskFlow.Api.DTOs;
using TaskFlow.Api.Entities;

namespace TaskFlow.Api.Repositories.Interfaces;

public interface ITransactionRepository
{
    Task<(List<Transaction> Items, int Total)> SearchAsync(int userId, MonthRange month, TransactionQuery query, CancellationToken ct);
    Task<Transaction?> GetAsync(int userId, int id, CancellationToken ct);
    /// <summary>Tổng tiền theo loại. month = null là toàn thời gian.</summary>
    Task<(decimal Income, decimal Expense)> GetTotalsAsync(int userId, MonthRange? month, CancellationToken ct);
    Task<List<CategoryTotal>> GetExpenseByCategoryAsync(int userId, MonthRange month, CancellationToken ct);
    Task AddAsync(Transaction transaction, CancellationToken ct);
    Task RemoveAsync(Transaction transaction, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
