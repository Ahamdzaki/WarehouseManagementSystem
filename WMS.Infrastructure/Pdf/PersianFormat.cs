using System.Globalization;

namespace WMS.Infrastructure.Pdf;

// Persian digits, amounts and Shamsi dates for printable documents.
public static class PersianFormat
{
    private const char FirstPersianDigit = '۰';
    private const char PersianThousands = '٬';
    private const char PersianDecimal = '٫';

    private const char LeftToRightIsolate = '⁦';
    private const char PopIsolate = '⁩';

    private static readonly PersianCalendar Calendar = new();
    private static readonly TimeSpan KabulOffset = new(4, 30, 0);

    public static string ToPersianDigits(string value) =>
        string.Create(value.Length, value, static (span, source) =>
        {
            for (var i = 0; i < source.Length; i++)
                span[i] = char.IsAsciiDigit(source[i])
                    ? (char)(FirstPersianDigit + (source[i] - '0'))
                    : source[i];
        });

    // Dollars always show cents; Afghani shows decimals only when it has them.
    public static string Money(decimal amount, string currency)
    {
        var isAfn = currency.Trim().Equals(
            "AFN", StringComparison.OrdinalIgnoreCase);
        var format = isAfn && decimal.IsInteger(amount) ? "#,0" : "#,0.00";

        return $"{Localize(amount, format)} {PdfLabels.Translate(currency)}";
    }

    public static string Number(decimal value) =>
        Localize(value, "#,0.######");

    // Business dates carry no time zone, so they are used as they are.
    public static string ShamsiDate(DateTime date) =>
        ToPersianDigits(string.Create(
            CultureInfo.InvariantCulture,
            $"{Calendar.GetYear(date):0000}/{Calendar.GetMonth(date):00}/{Calendar.GetDayOfMonth(date):00}"));

    public static string ShamsiDateTime(DateTime date) =>
        $"{ShamsiDate(date)} {ToPersianDigits(date.ToString("HH:mm", CultureInfo.InvariantCulture))}";

    public static DateTime KabulNow() => DateTime.UtcNow + KabulOffset;

    // Keeps phone numbers, invoice numbers, emails and codes left-to-right.
    public static string Ltr(string value) =>
        $"{LeftToRightIsolate}{value}{PopIsolate}";

    private static string Localize(decimal value, string format) =>
        ToPersianDigits(value.ToString(format, CultureInfo.InvariantCulture)
            .Replace('.', PersianDecimal)
            .Replace(',', PersianThousands));
}
