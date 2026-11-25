using System.ComponentModel.DataAnnotations;

namespace WMS.Core.DTOs;

public class CreateCustomerRequest
{
    [Required]
    public string CustomerName { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Address { get; set; }

    public string? PhoneNumber { get; set; }
}

public class UpdateCustomerRequest
{
    [Required]
    public string CustomerName { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Address { get; set; }

    public string? PhoneNumber { get; set; }

    public bool IsActive { get; set; }
}

public class CustomerResponse
{
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? PhoneNumber { get; set; }
    public bool IsActive { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}