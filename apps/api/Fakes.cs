using YegLens.Application.Interfaces;

namespace YegLens.Api;

internal sealed class FakeCacheService : ICacheService
{
    private readonly Dictionary<string, object> _store = new();

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        if (_store.TryGetValue(key, out var value) && value is T typedValue)
            return Task.FromResult<T?>(typedValue);
        return Task.FromResult<T?>(default);
    }

    public Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default)
    {
        _store[key] = value!;
        return Task.CompletedTask;
    }

    public Task InvalidateAsync(string keyPattern, CancellationToken cancellationToken = default)
    {
        var keysToRemove = _store.Keys
            .Where(k => keyPattern == "*" || (keyPattern.EndsWith("*") && k.StartsWith(keyPattern.TrimEnd('*'))) || k == keyPattern)
            .ToList();

        foreach (var key in keysToRemove)
            _store.Remove(key);

        return Task.CompletedTask;
    }
}

internal sealed class FakeMessageBus : IMessageBus
{
    public bool IsConnected => true;
    public List<object> PublishedMessages { get; } = [];

    public Task PublishAsync<T>(T message, CancellationToken cancellationToken = default)
    {
        PublishedMessages.Add(message!);
        return Task.CompletedTask;
    }

    public Task SubscribeAsync(
        string queueName,
        IReadOnlyCollection<string> routingKeys,
        Func<MessageContext, CancellationToken, Task> handler,
        CancellationToken cancellationToken = default) => Task.CompletedTask;
}
