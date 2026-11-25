using System.ComponentModel.DataAnnotations;
using WMS.Core.Identity;

namespace WMS.Core.Entities;

public class Customer
{
    public Guid CustomerId { get; set; }

    [Required]
    public string CustomerName { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Address { get; set; }

    public string? PhoneNumber { get; set; }

    public bool IsActive { get; set; } = true;

    public Guid? CreatedByUserId { get; set; }
    public ApplicationUser? CreatedByUser { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public List<SalesInvoice> SalesInvoices { get; set; } = new();
}