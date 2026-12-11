namespace TaskManager.Api.Services;

public sealed class DeadlineClock
{
    private readonly TimeZoneInfo _timeZone;

    public DeadlineClock(IConfiguration configuration)
    {
        var id = configuration["App:TimeZoneId"] ?? "Europe/Minsk";
        _timeZone = TimeZoneInfo.FindSystemTimeZoneById(id);
    }

    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _timeZone));

    public DateTime NormalizeDate(DateTime value) => DateTime.SpecifyKind(value.Date, DateTimeKind.Unspecified);

    public bool IsOverdue(DateTime value) => DateOnly.FromDateTime(value) < Today;

    public DateTime DueAtUtc(DateTime value)
    {
        var localEndOfDay = DateTime.SpecifyKind(value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(localEndOfDay, _timeZone);
    }
}
