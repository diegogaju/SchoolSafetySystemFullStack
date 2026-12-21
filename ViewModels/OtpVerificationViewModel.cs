using System.ComponentModel.DataAnnotations;

namespace SchoolSafetyManagementSystem.ViewModels;

public class OtpVerificationViewModel
{
    [Required]
    [Display(Name = "Verification code")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "Enter the six-digit verification code.")]
    public string Code { get; set; } = string.Empty;

    public string ChallengeId { get; set; } = string.Empty;

}
