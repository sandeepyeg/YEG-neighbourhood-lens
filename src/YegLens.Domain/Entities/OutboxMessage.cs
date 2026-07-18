namespace YegLens.Domain.Entities;

public class OutboxMessage
{
    public Guid Id { get; private set; }
    public string EventType { get; private set; } = null!;
    public string EventData { get; private set; } = null!;
    public DateTime OccurredUtc { get; private set; }
    public DateTime? ProcessedUtc { get; private set; }
    public string? Error { get; private set; }
    public int RetryCount { get; private set; }

    private OutboxMessage() { }

    public static OutboxMessage Create(string eventType, string eventData)
    {
        return new OutboxMessage
        {
            Id = Guid.CreateVersion7(),
            EventType = eventType,
            EventData = eventData,
            OccurredUtc = DateTime.UtcNow
        };
    }
}
