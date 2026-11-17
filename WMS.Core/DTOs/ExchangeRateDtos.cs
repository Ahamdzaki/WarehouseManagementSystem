using System.ComponentModel.DataAnnotations;

namespace WMS.Core.DTOs;

public class CreateExchangeRateRequest
{
    public Guid CurrencyId { get; set; }

    [Range(0.000001, 1000000000)]
    public decimal Rate { get; set; }

    public DateTime EffectiveDate { get; set; }
}

// CurrencyId is not here on purpose: a rate belongs to one currency.
// To change the currency, create a new rate.
public class UpdateExchangeRateRequest
{
    [Range(0.000001, 1000000000)]
    public decimal Rate { get; set; }

    public DateTime EffectiveDate { get; set; }
}

public class ExchangeRateResponse
{
    public Guid ExchangeRateId { get; set; }
    public Guid CurrencyId { get; set; }
    public decimal Rate { get; set; }
    public DateTime EffectiveDate { get; set; }
    public DateTime CreatedAt { get; set; }
}