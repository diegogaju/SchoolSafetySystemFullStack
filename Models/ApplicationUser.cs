using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace SchoolSafetyManagementSystem.Models;

/// <summary>
/// Extends ASP.NET Core Identity's IdentityUser with a display name
/// and a navigation property to incidents reported by this user.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Required]
    [StringLength(100)]
    [Display(Name = "Display name")]
    public string DisplayName { get; set; } = string.Empty;

    public ICollection<Incident> ReportedIncidents { get; set; } = new List<Incident>();
}
