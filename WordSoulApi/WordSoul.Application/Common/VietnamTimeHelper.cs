namespace WordSoul.Application.Common;

public static class VietnamTimeHelper
{
    public static readonly TimeSpan VietnamUtcOffset = TimeSpan.FromHours(7);

    public static DateTime ToVietnamDate(DateTime timestamp)
    {
        var utc = timestamp.Kind == DateTimeKind.Local
            ? timestamp.ToUniversalTime()
            : DateTime.SpecifyKind(timestamp, DateTimeKind.Utc);
        return utc.Add(VietnamUtcOffset).Date;
    }

    public static DateTime GetVietnamToday(DateTime utcNow) => ToVietnamDate(utcNow);
}
