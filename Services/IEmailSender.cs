namespace SchoolSafetyManagementSystem.Services;

public interface IEmailSender
{
    Task SendOtpAsync(string recipientEmail, string code, CancellationToken cancellationToken = default);
}
