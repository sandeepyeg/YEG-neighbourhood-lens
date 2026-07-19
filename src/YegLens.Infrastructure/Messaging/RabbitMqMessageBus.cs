using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using YegLens.Application.Interfaces;

namespace YegLens.Infrastructure.Messaging;

public class RabbitMqMessageBus : IMessageBus, IDisposable
{
    private readonly IConnection _connection;
    private readonly IChannel _channel;
    private readonly string _exchangeName = "yeglens.events";

    public RabbitMqMessageBus(string host, string username, string password)
    {
        var factory = new ConnectionFactory();
        if (host.StartsWith("amqp://") || host.StartsWith("amqps://"))
        {
            factory.Uri = new Uri(host);
        }
        else
        {
            factory.HostName = host;
            factory.UserName = username;
            factory.Password = password;
        }

        _connection = factory.CreateConnectionAsync().GetAwaiter().GetResult();
        _channel = _connection.CreateChannelAsync().GetAwaiter().GetResult();
        _channel.ExchangeDeclareAsync(_exchangeName, ExchangeType.Topic, durable: true).GetAwaiter().GetResult();
    }

    public async Task PublishAsync<T>(T message, CancellationToken cancellationToken = default)
    {
        var eventType = typeof(T).Name;
        var json = JsonSerializer.Serialize(message);
        var body = Encoding.UTF8.GetBytes(json);

        var properties = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent,
            MessageId = Guid.CreateVersion7().ToString(),
            Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds()),
            Type = eventType
        };

        await _channel.BasicPublishAsync(
            exchange: _exchangeName,
            routingKey: eventType,
            mandatory: true,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);
    }

    public void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
    }
}
