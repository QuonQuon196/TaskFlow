using System.Globalization;

namespace TaskFlow.Api.Common;

/// <summary>Khoảng [Start, End) của một tháng.</summary>
public readonly record struct MonthRange(DateOnly Start, DateOnly End)
{
    public string Label => Start.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    public static MonthRange Parse(string? month, DateOnly today)
    {
        var start = new DateOnly(today.Year, today.Month, 1);

        if (!string.IsNullOrWhiteSpace(month))
        {
            if (!DateOnly.TryParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out start)
                || start.Year is < 2000 or > 2100)
                throw AppException.BadRequest("Tháng phải có dạng yyyy-MM, từ năm 2000 đến 2100.");
        }

        return new MonthRange(start, start.AddMonths(1));
    }
}
