using TaskFlow.Api.Entities;

namespace TaskFlow.Api.DTOs;

public record CategoryTotal(TransactionCategory Category, decimal Amount);

public record DashboardResponse(
    int CompletedTasks, int OverdueTasks, decimal MonthExpense, IReadOnlyList<CategoryTotal> ExpenseByCategory);
