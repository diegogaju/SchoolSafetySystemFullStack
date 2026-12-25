using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace SchoolSafetyManagementSystem.Services;

/// <summary>
/// Publishes OTP login events to a RabbitMQ queue so a separate
/// notification service can deliver them independently of the web app.
/// Falls back gracefully when RabbitMQ is unavailable in development.
/// </summary>
public sealed class RabbitMqOtpPublisher(
    IOptions<RabbitMqOptions> options,
    ILogger<RabbitMqOtpPublisher> logger) : IRabbitMqOtpPublisher
{
    private readonly RabbitMqOptions _options = options.Value;

    /// <summary>
    /// Serialises the OTP event payload and publishes it to the configured queue.
    /// Logs a warning and returns without throwing if the broker is unreachable.
    /// </summary>
    public Task PublishAsync(string email, string code, CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            logger.LogWarning("RabbitMQ OTP publishing is disabled; using the development OTP display.");
            return Task.CompletedTask;
        }

        try
        {
            var factory = new ConnectionFactory
            {
                HostName = _options.HostName,
                Port = _options.Port,
                UserName = _options.UserName,
                Password = _options.Password,
                VirtualHost = _options.VirtualHost,
                DispatchConsumersAsync = true
            };

            using var connection = factory.CreateConnection();
            using var channel = connection.CreateModel();
            channel.QueueDeclare(_options.OtpQueue, durable: true, exclusive: false, autoDelete: false);

            var payload = JsonSerializer.Serialize(new
            {
                Email = email,
                OtpCode = code,
                CreatedAtUtc = DateTime.UtcNow,
                Purpose = "School safety staff login verification"
            });
            var body = Encoding.UTF8.GetBytes(payload);
            var properties = channel.CreateBasicProperties();
            properties.Persistent = true;
            channel.BasicPublish(string.Empty, _options.OtpQueue, properties, body);

            logger.LogInformation("Published an OTP notification event for {Email} to queue {Queue}.", email, _options.OtpQueue);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "RabbitMQ is unavailable. The simulated OTP remains available for development verification.");
        }

        return Task.CompletedTask;
    }
}
