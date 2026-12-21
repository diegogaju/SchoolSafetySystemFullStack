namespace SchoolSafetyManagementSystem.Services;

public interface IRabbitMqOtpPublisher
{
    Task PublishAsync(string email, string code, CancellationToken cancellationToken = default);
}
