using System.ComponentModel.DataAnnotations;

namespace SchoolSafetyManagementSystem.Models;

public class IncidentCategory
{
    public int CategoryId { get; set; }

    [Required]
    [StringLength(80)]
    [Display(Name = "Category name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(255)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Incident> Incidents { get; set; } = new List<Incident>();
}
