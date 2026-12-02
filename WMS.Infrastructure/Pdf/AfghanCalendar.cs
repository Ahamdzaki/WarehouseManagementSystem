namespace WMS.Infrastructure.Pdf;

// The Afghan solar calendar, matching front-end/src/lib/shamsi-date.ts:
// 1 Hamal is 21 March, months 1-6 have 31 days, months 7-11 have 30, and the
// last month has 30 days when Gregorian year (Shamsi year + 621) is a leap year.
public static class AfghanCalendar
{
    private const int EpochYear = 1382;
    private static readonly int EpochDay = new DateOnly(2003, 3, 21).DayNumber;

    public static (int Year, int Month, int Day) FromGregorian(DateTime date)
    {
        var day = DateOnly.FromDateTime(date).DayNumber;
        var year = date.Year - 621;
        while (day < StartOfYear(year)) year--;
        while (day >= StartOfYear(year + 1)) year++;

        var dayOfYear = day - StartOfYear(year);
        if (dayOfYear < 186)
            return (year, dayOfYear / 31 + 1, dayOfYear % 31 + 1);

        var rest = dayOfYear - 186;
        return (year, rest / 30 + 7, rest % 30 + 1);
    }

    private static int StartOfYear(int year) =>
        EpochDay + (year - EpochYear) * 365 +
        LeapYearsBefore(year + 621) - LeapYearsBefore(EpochYear + 621);

    private static int LeapYearsBefore(int gregorianYear)
    {
        var previous = gregorianYear - 1;
        return previous / 4 - previous / 100 + previous / 400;
    }
}
