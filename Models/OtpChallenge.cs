namespace SchoolSafetyManagementSystem.Models;

public sealed record OtpChallenge(
    string Email,
    string Code,
    bool RememberMe,
    string? ReturnUrl,
    DateTime ExpiresAtUtc);
