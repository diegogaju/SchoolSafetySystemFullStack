using System.ComponentModel.DataAnnotations;

namespace SchoolSafetyManagementSystem.Models;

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
