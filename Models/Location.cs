using System.ComponentModel.DataAnnotations;

namespace SchoolSafetyManagementSystem.Models;

/// <summary>
/// Represents a physical location within the school where incidents can occur.
/// </summary>
public class Location
{
    public int LocationId { get; set; }

    [Required]
    [StringLength(100)]
    [Display(Name = "Location name")]
    public string Name { get; set; } = string.Empty;

    // Soft delete flag — inactive locations are hidden from dropdowns but kept for historical records
    public bool IsActive { get; set; } = true;

    public ICollection<Incident> Incidents { get; set; } = new List<Incident>();
}
