
using System.ComponentModel.DataAnnotations;

namespace WMS.Core.Entities;

public class ExchangeRate
{
    public Guid ExchangeRateId { get; set; }

    [Required]
    public Guid CurrencyId { get; set; }

    public decimal Rate { get; set; }

    public DateTime EffectiveDate { get; set; }

    public DateTime CreatedAt { get; set; }
}
