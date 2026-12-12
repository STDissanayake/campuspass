namespace Identity.Api.Services;

/// <summary>
/// Week 1: events are only logged. Week 3 replaces this with a Kafka producer
/// (Confluent.Kafka) publishing to topics like "user.registered".
/// </summary>
public interface IEventPublisher
{
    Task PublishAsync(string topic, string key, object payload, CancellationToken ct = default);
}

public class LoggingEventPublisher : IEventPublisher
{
    private readonly ILogger<LoggingEventPublisher> _logger;

    public LoggingEventPublisher(ILogger<LoggingEventPublisher> logger)
    {
        _logger = logger;
    }

    public Task PublishAsync(string topic, string key, object payload, CancellationToken ct = default)
    {
        _logger.LogInformation("Event (not sent yet) topic={Topic} key={Key} payload={@Payload}", topic, key, payload);
        return Task.CompletedTask;
    }
}
