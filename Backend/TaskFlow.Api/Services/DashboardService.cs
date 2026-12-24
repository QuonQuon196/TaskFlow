using TaskFlow.Api.Common;
using TaskFlow.Api.DTOs;
using TaskFlow.Api.Repositories.Interfaces;
using TaskFlow.Api.Services.Interfaces;

namespace TaskFlow.Api.Services;

public class DashboardService(ITaskRepository tasks, ITransactionRepository transactions, AppClock clock)
    : IDashboardService
{
    public async Task<DashboardResponse> GetAsync(int userId, string? month, CancellationToken ct)
    {
        var range = MonthRange.Parse(month, clock.Today);

        // DbContext không chạy song song được nên await lần lượt
        var completed = await tasks.CountCompletedAsync(userId, ct);
        var overdue = await tasks.CountOverdueAsync(userId, clock.Today, ct);
        var byCategory = await transactions.GetExpenseByCategoryAsync(userId, range, ct);

        return new(completed, overdue, byCategory.Sum(x => x.Amount), byCategory);
    }
}
