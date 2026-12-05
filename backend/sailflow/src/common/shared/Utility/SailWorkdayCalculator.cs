namespace SleveenAdmin.Sailflow.Utility;

/// <summary>
/// 全局时限截止时刻：自然日按日历加天；工作日跳过周六、周日（不含节假日表）。
/// </summary>
public static class SailWorkdayCalculator
{
    public const string DayTypeCalendar = "calendar";
    public const string DayTypeWorkday = "workday";

    /// <summary>
    /// 自 <paramref name="startUtc"/> 起增加 <paramref name="days"/> 天，保留时刻。
    /// </summary>
    public static DateTime AddLimitDays(DateTime startUtc, int days, string? dayType)
    {
        if (days <= 0)
            return startUtc;

        var utc = EnsureUtc(startUtc);
        if (string.Equals(dayType, DayTypeWorkday, StringComparison.OrdinalIgnoreCase))
            return AddWorkdays(utc, days);

        return utc.AddDays(days);
    }

    static DateTime AddWorkdays(DateTime startUtc, int days)
    {
        var cursor = startUtc;
        var left = days;
        while (left > 0)
        {
            cursor = cursor.AddDays(1);
            if (cursor.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                continue;
            left--;
        }
        return cursor;
    }

    static DateTime EnsureUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
}
