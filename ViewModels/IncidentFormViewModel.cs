using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SchoolSafetyManagementSystem.Models;

namespace SchoolSafetyManagementSystem.ViewModels;

/// <summary>
/// ViewModel used for both creating and editing an incident.
/// Combines the core incident fields with the optional detail fields
/// (witnesses, actions taken, outcome) so the form stays on one page.
/// </summary>
public class IncidentFormViewModel
{
    // 0 on create, populated on edit
    public int IncidentId { get; set; }

    [Required]
    [StringLength(20)]
    [RegularExpression(@"^[A-Za-z0-9][A-Za-z0-9\-/]*$", ErrorMessage = "Use letters, numbers, hyphens, or slashes only.")]
    [Display(Name = "Incident reference")]
    public string IncidentReference { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.DateTime)]
    [Display(Name = "Incident date and time")]
    public DateTime IncidentDate { get; set; } = DateTime.Now;

    [Range(1, int.MaxValue, ErrorMessage = "Select a location.")]
    [Display(Name = "Location")]
    public int LocationId { get; set; }

    [Required]
    [StringLength(100)]
    [Display(Name = "Reporter name")]
    public string ReporterName { get; set; } = string.Empty;

    [StringLength(150)]
    [Display(Name = "Reporter contact")]
    public string? ReporterContact { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Select a category.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Required]
    public IncidentStatus Status { get; set; } = IncidentStatus.Reported;

    [Required]
    public IncidentSeverity Severity { get; set; } = IncidentSeverity.Medium;

    [StringLength(2000)]
    [Display(Name = "Resolution notes")]
    public string? ResolutionNotes { get; set; }

    [StringLength(2000)]
    public string? Witnesses { get; set; }

    [StringLength(2000)]
    [Display(Name = "Actions taken")]
    public string? ActionsTaken { get; set; }

    [StringLength(2000)]
    public string? Outcome { get; set; }

    public IEnumerable<SelectListItem> Categories { get; set; } = Enumerable.Empty<SelectListItem>();

    public IEnumerable<SelectListItem> Locations { get; set; } = Enumerable.Empty<SelectListItem>();
}
