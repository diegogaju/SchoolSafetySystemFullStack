using System.ComponentModel.DataAnnotations;

namespace SchoolSafetyManagementSystem.Models;

public class Location
{
    public int LocationId { get; set; }

    [Required]
    [StringLength(100)]
    [Display(Name = "Location name")]
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public ICollection<Incident> Incidents { get; set; } = new List<Incident>();
}
