using System.ComponentModel.DataAnnotations;

namespace SchoolSafetyManagementSystem.Models;

/// <summary>
/// Represents a safety incident reported within the school.
/// </summary>
public class Incident
{
    // Primary key
    public int IncidentId { get; set; }

    // Unique human-readable reference code e.g. INC-2024-001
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
    public DateTime IncidentDate { get; set; }

    // Snapshot of the location name at the time of reporting
    [Required]
    [StringLength(150)]
    public string Location { get; set; } = string.Empty;

    // FK to the Locations table — nullable because legacy records may not have one
    public int? LocationId { get; set; }
    public Location? LocationReference { get; set; }

    [Required]
    [StringLength(100)]
    [Display(Name = "Reporter name")]
    public string ReporterName { get; set; } = string.Empty;

    [StringLength(150)]
    [Display(Name = "Reporter contact")]
    public string? ReporterContact { get; set; }

    // Links to the Identity user who submitted the report
    public string? ReportedByUserId { get; set; }
    public ApplicationUser? ReportedByUser { get; set; }

    [Display(Name = "Category")]
    public int CategoryId { get; set; }
    public IncidentCategory? Category { get; set; }

    [Required]
    public IncidentStatus Status { get; set; } = IncidentStatus.Reported;

    [Required]
    public IncidentSeverity Severity { get; set; } = IncidentSeverity.Medium;

    [StringLength(2000)]
    [Display(Name = "Resolution notes")]
    public string? ResolutionNotes { get; set; }

    public DateTime CreatedAt { get; set; }

    // Null until the record has been edited at least once
    public DateTime? UpdatedAt { get; set; }

    // Optional one-to-one detail record with witnesses and actions taken
    public IncidentDetail? Details { get; set; }
}
