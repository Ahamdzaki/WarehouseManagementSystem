
using System.ComponentModel.DataAnnotations;

namespace WMS.Core.Entities;

public class Unit
{
    public Guid UnitId { get; set; }

    [Required]
    public string UnitName { get; set; } = string.Empty;

    [Required]
    public string Abbreviation { get; set; } = string.Empty;

}
