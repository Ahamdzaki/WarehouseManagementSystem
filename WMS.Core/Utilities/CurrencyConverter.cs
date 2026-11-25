namespace WMS.Core.Utilities;

public static class CurrencyConverter
{
    // ExchangeRate follows the WMS convention: 1 USD = ExchangeRate AFN.
    public static (decimal Usd, decimal Afn) ConvertToUsdAndAfn(
        decimal amount,
        string currencyCode,
        decimal exchangeRate)
    {
        if (exchangeRate <= 0)
            throw new ArgumentException(
                "The exchange rate must be greater than zero.");

        var code = currencyCode.Trim().ToUpperInvariant();

        if (code == "USD")
        {
            return (
                Math.Round(amount, 2, MidpointRounding.AwayFromZero),
                Math.Round(amount * exchangeRate, 2, MidpointRounding.AwayFromZero));
        }

        if (code == "AFN")
        {
            return (
                Math.Round(amount / exchangeRate, 2, MidpointRounding.AwayFromZero),
                Math.Round(amount, 2, MidpointRounding.AwayFromZero));
        }

        throw new ArgumentException(
            "Only USD and AFN amounts can be converted.");
    }
}
