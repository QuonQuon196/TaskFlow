using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Api.DTOs;

public class PageQuery
{
    [Range(1, 100000, ErrorMessage = "Trang không hợp lệ.")]
    public int Page { get; init; } = 1;

    [Range(1, 100, ErrorMessage = "Kích thước trang từ 1 đến 100.")]
    public int PageSize { get; init; } = 20;
}

public record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalItems);
