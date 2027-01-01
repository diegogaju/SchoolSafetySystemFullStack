using System.ComponentModel.DataAnnotations;

namespace SchoolSafetyManagementSystem.Models;

/// <summary>
/// Stores the extended detail fields for an incident in a separate table.
/// Kept as a one-to-one relationship so the main Incidents table stays lean
/// and these optional fields don't add noise to list queries.
/// </summary>
public class IncidentDetail
{
    public int IncidentDetailId { get; set; }
    public int IncidentId { get; set; }
    public Incident Incident { get; set; } = null!;

    [StringLength(2000)]
    public string? Witnesses { get; set; }

    [StringLength(2000)]
    [Display(Name = "Actions taken")]
    public string? ActionsTaken { get; set; }

    [StringLength(2000)]
    public string? Outcome { get; set; }
}
