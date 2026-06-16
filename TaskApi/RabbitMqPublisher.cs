using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Metadata;
using RabbitMQ.Client;

namespace TaskApi;

public interface IMessagePublisher
{
    void PublishTaskCompleted(Guid taskId, string title, DateTimeOffset completedAt, Priority priority);
}

public class RabbitMqPublisher : IMessagePublisher, IDisposable
{
    private readonly IConnection? _connection;
    private readonly RabbitMQ.Client.IModel? _channel;
    private readonly ILogger<RabbitMqPublisher> _logger;

    public RabbitMqPublisher(IConfiguration configuration, ILogger<RabbitMqPublisher> logger)
    {
        _logger = logger;
        try
        {
            var factory = new ConnectionFactory { HostName = configuration["RabbitMQ:Host"] ?? "localhost" };
            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();
            _channel.ExchangeDeclare(exchange: "task.events", type: ExchangeType.Direct, durable: true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, string.Empty);
        }
    }

    public void PublishTaskCompleted(Guid taskId, string title, DateTimeOffset completedAt, Priority priority)
    {
        if (_channel is null || !_channel.IsOpen)
        {
            _logger.LogWarning(string.Empty);
            return;
        }

        try
        {
            var message = new
            {
                taskId = taskId,
                title = title,
                completedAt = completedAt.ToString("O"),
                priority = priority.ToString()
            };

            var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));

            _channel.BasicPublish(
                exchange: "task.events",
                routingKey: "task.completed",
                basicProperties: null,
                body: body);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, string.Empty);
        }
    }

    public void Dispose()
    {
        _channel?.Close();
        _channel?.Dispose();
        _connection?.Close();
        _connection?.Dispose();
    }
}