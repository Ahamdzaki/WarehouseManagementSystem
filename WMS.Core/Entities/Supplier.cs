
using System.ComponentModel.DataAnnotations;

namespace WMS.Core.Entities;

public class Supplier
{
    public Guid SupplierId { get; set; }

    [Required]
    public string SupplierName { get; set; } = string.Empty;

    public string? Address { get; set; }

    public string? PhoneNumber { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
