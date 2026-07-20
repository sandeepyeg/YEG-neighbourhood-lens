namespace YegLens.Application.Interfaces;

public interface IMessageBus
{
    Task PublishAsync<T>(T message, CancellationToken cancellationToken = default);

    Task SubscribeAsync(
        string queueName,
        IReadOnlyCollection<string> routingKeys,
        Func<MessageContext, CancellationToken, Task> handler,
        CancellationToken cancellationToken = default);

    bool IsConnected { get; }
}

public record MessageContext(
    string RoutingKey,
    string MessageType,
    ReadOnlyMemory<byte> Body,
    string MessageId)
{
    public T Deserialize<T>()
    {
        var json = System.Text.Encoding.UTF8.GetString(Body.Span);
        return System.Text.Json.JsonSerializer.Deserialize<T>(json)
            ?? throw new InvalidOperationException($"Failed to deserialize {MessageType} from queue message {MessageId}");
    }
}
