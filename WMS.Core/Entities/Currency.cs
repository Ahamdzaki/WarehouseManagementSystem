
using System.ComponentModel.DataAnnotations;

namespace WMS.Core.Entities;

public class Currency
{
    public Guid CurrencyId { get; set; }

    [Required]
    public string CurrencyCode { get; set; } = string.Empty;

    [Required]
    public string CurrencyName { get; set; } = string.Empty;

    [Required]
    public string Symbol { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
