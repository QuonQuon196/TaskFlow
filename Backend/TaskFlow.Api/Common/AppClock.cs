namespace TaskFlow.Api.Common;

public class AppClock(TimeProvider timeProvider, IConfiguration config)
{
    private readonly TimeZoneInfo _zone =
        TimeZoneInfo.FindSystemTimeZoneById(config["App:TimeZone"] ?? "Asia/Ho_Chi_Minh");

    public DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), _zone).DateTime);
}
