
using System.ComponentModel.DataAnnotations;

namespace WMS.Core.Entities;

public class Category
{
    public Guid CategoryId { get; set; }

    [Required]
    public string CategoryName { get; set; } = string.Empty;

    public string? Description { get; set; }
}
