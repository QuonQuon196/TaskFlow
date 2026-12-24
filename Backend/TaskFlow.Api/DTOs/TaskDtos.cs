using System.ComponentModel.DataAnnotations;
using TaskFlow.Api.Entities;

namespace TaskFlow.Api.DTOs;

public class TaskQuery : PageQuery
{
    public TaskItemStatus? Status { get; init; }
    public TaskPriority? Priority { get; init; }

    [StringLength(100, ErrorMessage = "Từ khóa tối đa 100 ký tự.")]
    public string? Keyword { get; init; }
}

public class TaskRequest
{
    [Required(ErrorMessage = "Vui lòng nhập tiêu đề.")]
    [StringLength(200, ErrorMessage = "Tiêu đề tối đa 200 ký tự.")]
    public string? Title { get; init; }

    [StringLength(1000, ErrorMessage = "Mô tả tối đa 1000 ký tự.")]
    public string? Description { get; init; }

    public TaskItemStatus Status { get; init; } = TaskItemStatus.Todo;
    public TaskPriority Priority { get; init; } = TaskPriority.Medium;
    public DateOnly? DueDate { get; init; }
}

public class TaskStatusRequest
{
    [Required(ErrorMessage = "Vui lòng chọn trạng thái.")]
    public TaskItemStatus? Status { get; init; }
}

public record TaskResponse(
    int Id, string Title, string? Description, TaskItemStatus Status, TaskPriority Priority,
    DateOnly? DueDate, bool IsOverdue, DateTime? CompletedAt);
