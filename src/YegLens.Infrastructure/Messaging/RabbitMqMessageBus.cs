using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using YegLens.Application.Interfaces;

namespace YegLens.Infrastructure.Messaging;

public class RabbitMqMessageBus : IMessageBus, IDisposable
{
    private readonly IConnection _connection;
    private readonly IChannel _publishChannel;
    private readonly ILogger<RabbitMqMessageBus> _logger;
    private readonly string _exchangeName = "yeglens.events";
    private readonly ConcurrentDictionary<string, string> _consumerTags = new();
    private readonly ConcurrentBag<IChannel> _consumerChannels = new();
    private readonly SemaphoreSlim _publishLock = new(1, 1);

    public bool IsConnected => _connection.IsOpen && _publishChannel.IsOpen;

    public RabbitMqMessageBus(string host, string username, string password, ILogger<RabbitMqMessageBus> logger)
    {
        _logger = logger;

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
        _publishChannel = _connection.CreateChannelAsync().GetAwaiter().GetResult();
        _publishChannel.ExchangeDeclareAsync(_exchangeName, ExchangeType.Topic, durable: true).GetAwaiter().GetResult();

        _publishChannel.BasicReturnAsync += (_, ea) =>
        {
            _logger.LogWarning(
                "Message {MessageId} ({RoutingKey}) was returned as unroutable (replyCode={ReplyCode})",
                ea.BasicProperties?.MessageId ?? "?",
                ea.RoutingKey,
                ea.ReplyCode);
            return Task.CompletedTask;
        };

        _logger.LogInformation("RabbitMQ connected to {Host}, exchange {Exchange}", host, _exchangeName);
    }

    public async Task DeclareTopologyAsync(CancellationToken cancellationToken = default)
    {
        await _publishChannel.QueueDeclareAsync("yeglens.import.commands", durable: true, exclusive: false, autoDelete: false,
            cancellationToken: cancellationToken);
        await _publishChannel.QueueBindAsync("yeglens.import.commands", _exchangeName, "ImportDatasetRequested",
            cancellationToken: cancellationToken);
        await _publishChannel.QueueBindAsync("yeglens.import.commands", _exchangeName, "ImportAllDatasetsRequested",
            cancellationToken: cancellationToken);
        await _publishChannel.QueueBindAsync("yeglens.import.commands", _exchangeName, "AggregationRebuildRequested",
            cancellationToken: cancellationToken);

        await _publishChannel.QueueDeclareAsync("yeglens.cache.invalidation", durable: true, exclusive: false, autoDelete: false,
            cancellationToken: cancellationToken);
        await _publishChannel.QueueBindAsync("yeglens.cache.invalidation", _exchangeName, "DatasetImportCompleted",
            cancellationToken: cancellationToken);
        await _publishChannel.QueueBindAsync("yeglens.cache.invalidation", _exchangeName, "DatasetImportFailed",
            cancellationToken: cancellationToken);
        await _publishChannel.QueueBindAsync("yeglens.cache.invalidation", _exchangeName, "NeighbourhoodMetricsChanged",
            cancellationToken: cancellationToken);
        await _publishChannel.QueueBindAsync("yeglens.cache.invalidation", _exchangeName, "CacheInvalidationRequested",
            cancellationToken: cancellationToken);

        _logger.LogInformation("RabbitMQ topology declared");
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

        await _publishLock.WaitAsync(cancellationToken);
        try
        {
            await _publishChannel.BasicPublishAsync(
                exchange: _exchangeName,
                routingKey: eventType,
                mandatory: true,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken);

            _logger.LogDebug("Published {MessageType} with routing key {RoutingKey}", eventType, eventType);
        }
        finally
        {
            _publishLock.Release();
        }
    }

    public async Task SubscribeAsync(
        string queueName,
        IReadOnlyCollection<string> routingKeys,
        Func<MessageContext, CancellationToken, Task> handler,
        CancellationToken cancellationToken = default)
    {
        var channel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);
        _consumerChannels.Add(channel);

        await channel.QueueDeclareAsync(queueName, durable: true, exclusive: false, autoDelete: false);
        foreach (var routingKey in routingKeys)
        {
            await channel.QueueBindAsync(queueName, _exchangeName, routingKey);
        }

        await channel.BasicQosAsync(0, 1, false);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var ctx = new MessageContext(
                ea.RoutingKey ?? "",
                ea.BasicProperties?.Type ?? "",
                ea.Body,
                ea.BasicProperties?.MessageId ?? "");

            try
            {
                await handler(ctx, cancellationToken);
                await channel.BasicAckAsync(ea.DeliveryTag, false);
                _logger.LogDebug("Acked message {MessageType} (routingKey={RoutingKey}) from queue {Queue}",
                    ea.BasicProperties?.Type, ea.RoutingKey, queueName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process message (routingKey={RoutingKey}) from queue {Queue}",
                    ea.RoutingKey, queueName);
                var requeue = ex is not InvalidOperationException and not JsonException;
                await channel.BasicNackAsync(ea.DeliveryTag, false, requeue);
            }
        };

        var consumerTag = await channel.BasicConsumeAsync(queueName, false, consumer);
        _consumerTags[queueName] = consumerTag;

        _logger.LogInformation("Subscribed queue {Queue} with routing keys [{RoutingKeys}]",
            queueName, string.Join(", ", routingKeys));
    }

    public void Dispose()
    {
        foreach (var channel in _consumerChannels)
        {
            channel.Dispose();
        }

        _publishChannel?.Dispose();
        _publishLock.Dispose();
        _connection?.Dispose();
    }
}
