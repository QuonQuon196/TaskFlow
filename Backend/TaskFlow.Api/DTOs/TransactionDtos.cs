using System.ComponentModel.DataAnnotations;
using TaskFlow.Api.Entities;

namespace TaskFlow.Api.DTOs;

public class TransactionQuery : PageQuery
{
    public string? Month { get; init; }
    public TransactionType? Type { get; init; }
    public TransactionCategory? Category { get; init; }
}

public class TransactionRequest : IValidatableObject
{
    [Required(ErrorMessage = "Vui lòng chọn loại thu/chi.")]
    public TransactionType? Type { get; init; }

    [Required(ErrorMessage = "Vui lòng chọn danh mục.")]
    public TransactionCategory? Category { get; init; }

    [Required(ErrorMessage = "Vui lòng nhập số tiền.")]
    [Range(typeof(decimal), "0.01", "999999999999", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Số tiền phải lớn hơn 0 và không quá 999.999.999.999.")]
    public decimal? Amount { get; init; }

    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? Note { get; init; }

    [Required(ErrorMessage = "Vui lòng chọn ngày.")]
    public DateOnly? TransactionDate { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        var isIncomeCategory = Category is TransactionCategory.Salary or TransactionCategory.PartTime
            or TransactionCategory.Allowance or TransactionCategory.OtherIncome;

        if (isIncomeCategory != (Type == TransactionType.Income))
            yield return new ValidationResult("Danh mục không phù hợp với loại thu/chi.", [nameof(Category)]);

        if (TransactionDate!.Value.Year is < 2000 or > 2100)
            yield return new ValidationResult("Năm phải từ 2000 đến 2100.", [nameof(TransactionDate)]);
    }
}

public record TransactionResponse(
    int Id, TransactionType Type, TransactionCategory Category, decimal Amount,
    string? Note, DateOnly TransactionDate);

public record SummaryResponse(string Month, decimal Income, decimal Expense, decimal MonthNet, decimal TotalBalance);
