namespace WMS.Core.Utilities;

// The business runs on Kabul time (UTC+04:30, no daylight saving), while the
// server may run in UTC (as most hosts do). "Today" for business dates such as
// invoice and payment dates is the Kabul calendar date.
public static class KabulClock
{
    private static readonly TimeSpan Offset = new(4, 30, 0);

    public static DateTime Today => TodayAt(DateTime.UtcNow);

    // The Kabul date at a given UTC instant.
    public static DateTime TodayAt(DateTime utcNow) =>
        DateTime.SpecifyKind((utcNow + Offset).Date, DateTimeKind.Unspecified);

    // Business dates may be today in Kabul or any earlier day, never later.
    public static void EnsureNotFuture(DateTime date, string name)
    {
        if (date.Date > Today)
            throw new ArgumentException($"{name} cannot be in the future.");
    }
}
