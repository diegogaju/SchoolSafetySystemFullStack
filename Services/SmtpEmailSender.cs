using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace SchoolSafetyManagementSystem.Services;

/// <summary>
/// Sends OTP verification emails via SMTP.
/// Requires Smtp section to be configured in appsettings or user secrets.
/// </summary>
public sealed class SmtpEmailSender(
    IOptions<SmtpOptions> options,
    ILogger<SmtpEmailSender> logger) : IEmailSender
{
    private readonly SmtpOptions _options = options.Value;

    /// <summary>
    /// Builds and sends an HTML email containing the one-time verification code.
    /// Throws if SMTP is disabled or misconfigured.
    /// </summary>
    public async Task SendOtpAsync(string recipientEmail, string code, CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            throw new InvalidOperationException("SMTP email delivery is disabled. Configure Smtp in appsettings or user secrets before using OTP login.");
        }

        if (string.IsNullOrWhiteSpace(_options.Host) ||
            string.IsNullOrWhiteSpace(_options.UserName) ||
            string.IsNullOrWhiteSpace(_options.Password) ||
            string.IsNullOrWhiteSpace(_options.FromAddress))
        {
            throw new InvalidOperationException("SMTP email delivery is not configured. Set the SMTP host, credentials, and sender address.");
        }

        using var message = new MailMessage
        {
            From = new MailAddress(_options.FromAddress, _options.FromName),
            Subject = "Your School Safety verification code",
            IsBodyHtml = true,
            Body = $"<p>Your School Safety System verification code is:</p><p style=\"font-size:28px;font-weight:700;letter-spacing:8px\">{code}</p><p>This code expires in five minutes. If you did not request it, you can safely ignore this message.</p>"
        };
        message.To.Add(new MailAddress(recipientEmail));

        using var client = new SmtpClient(_options.Host, _options.Port)
        {
            EnableSsl = _options.EnableSsl,
            Credentials = new NetworkCredential(_options.UserName, _options.Password),
            DeliveryMethod = SmtpDeliveryMethod.Network
        };

        cancellationToken.ThrowIfCancellationRequested();
        await client.SendMailAsync(message, cancellationToken);
        logger.LogInformation("Sent an OTP email to {RecipientEmail}.", recipientEmail);
    }
}
