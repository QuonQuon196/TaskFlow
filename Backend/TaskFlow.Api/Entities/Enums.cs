namespace TaskFlow.Api.Entities;

// Không đặt tên "TaskStatus" để tránh trùng System.Threading.Tasks.TaskStatus
public enum TaskItemStatus { Todo, InProgress, Done }

public enum TaskPriority { Low, Medium, High }

public enum TransactionType { Income, Expense }

public enum TransactionCategory
{
    Salary, PartTime, Allowance, OtherIncome,
    Food, Transport, Study, Housing, Entertainment, Shopping, Health, OtherExpense
}
