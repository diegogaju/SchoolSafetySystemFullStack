using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SchoolSafetyManagementSystem.ViewModels;

/// <summary>
/// ViewModel for the create and edit user forms.
/// Password is optional on edit — leave blank to keep the existing one.
/// </summary>
public class UserFormViewModel
{
    // Null on create, populated on edit
    public string? UserId { get; set; }

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Display(Name = "Display name")]
    public string DisplayName { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8)]
    [Display(Name = "Password")]
    public string? Password { get; set; }

    [Required]
    [Display(Name = "System role")]
    public string Role { get; set; } = "SafetyStaff";

    public IEnumerable<SelectListItem> Roles { get; set; } = Enumerable.Empty<SelectListItem>();
}

/// <summary>
/// Lightweight read-only projection used in the users list view.
/// </summary>
public class UserListItemViewModel
{
    public string UserId { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;

    public bool EmailConfirmed { get; set; }
}
