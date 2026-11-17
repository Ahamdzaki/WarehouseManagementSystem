
using System.ComponentModel.DataAnnotations;

namespace WMS.Core.DTOs;

public class CreateSupplierRequest
{
    [Required]
    public string SupplierName { get; set; } = string.Empty;

    public string? Address { get; set; }

    public string? PhoneNumber { get; set; }
}

public class UpdateSupplierRequest
{
    [Required]
    public string SupplierName { get; set; } = string.Empty;

    public string? Address { get; set; }

    public string? PhoneNumber { get; set; }

    public bool IsActive { get; set; }
}

public class SupplierResponse
{
    public Guid SupplierId { get; set; }

    public string SupplierName { get; set; } = string.Empty;

    public string? Address { get; set; }

    public string? PhoneNumber { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
