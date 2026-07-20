using YegLens.Application.Interfaces;
using YegLens.Domain.Events;

namespace YegLens.Worker;

public class CacheInvalidationConsumer : BackgroundService
{
    private readonly IMessageBus _messageBus;
    private readonly ICacheService _cache;
    private readonly ICacheInvalidationPolicy _policy;
    private readonly ILogger<CacheInvalidationConsumer> _logger;

    private static readonly string[] RoutingKeys =
    [
        nameof(DatasetImportCompleted),
        nameof(DatasetImportFailed),
        nameof(NeighbourhoodMetricsChanged),
        nameof(CacheInvalidationRequested)
    ];

    public CacheInvalidationConsumer(
        IMessageBus messageBus,
        ICacheService cache,
        ICacheInvalidationPolicy policy,
        ILogger<CacheInvalidationConsumer> logger)
    {
        _messageBus = messageBus;
        _cache = cache;
        _policy = policy;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("CacheInvalidationConsumer starting");

        await _messageBus.SubscribeAsync(
            "yeglens.cache.invalidation",
            RoutingKeys,
            DispatchAsync,
            stoppingToken);

        _logger.LogInformation("CacheInvalidationConsumer ready");
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private Task DispatchAsync(MessageContext ctx, CancellationToken ct)
    {
        return ctx.RoutingKey switch
        {
            nameof(DatasetImportCompleted) => HandleDatasetImportCompleted(ctx.Deserialize<DatasetImportCompleted>(), ct),
            nameof(DatasetImportFailed) => HandleDatasetImportFailed(ctx.Deserialize<DatasetImportFailed>(), ct),
            nameof(NeighbourhoodMetricsChanged) => HandleNeighbourhoodMetricsChanged(ctx.Deserialize<NeighbourhoodMetricsChanged>(), ct),
            nameof(CacheInvalidationRequested) => HandleCacheInvalidationRequested(ctx.Deserialize<CacheInvalidationRequested>(), ct),
            _ => throw new InvalidOperationException($"Unsupported routing key: {ctx.RoutingKey}")
        };
    }

    private async Task HandleDatasetImportCompleted(DatasetImportCompleted evt, CancellationToken ct)
    {
        _logger.LogInformation("Cache invalidation triggered by DatasetImportCompleted (key={Key})", evt.DatasetKey);
        var patterns = await _policy.GetPatternsForDatasetKeyAsync(evt.DatasetKey, ct);
        foreach (var pattern in patterns)
        {
            await _cache.InvalidateAsync(pattern, ct);
            _logger.LogDebug("Invalidated pattern {Pattern} after {Key} import", pattern, evt.DatasetKey);
        }
        await _cache.InvalidateAsync(CacheKeys.DataSourcesPattern(), ct);
        await _cache.InvalidateAsync(CacheKeys.DataPattern(), ct);
    }

    private async Task HandleDatasetImportFailed(DatasetImportFailed evt, CancellationToken ct)
    {
        _logger.LogInformation("Cache invalidation triggered by DatasetImportFailed (key={Key})", evt.DatasetKey);
        await _cache.InvalidateAsync(CacheKeys.DataSourcesPattern(), ct);
        await _cache.InvalidateAsync(CacheKeys.DataPattern(), ct);
    }

    private async Task HandleNeighbourhoodMetricsChanged(NeighbourhoodMetricsChanged evt, CancellationToken ct)
    {
        _logger.LogInformation("Cache invalidation triggered by NeighbourhoodMetricsChanged (neighbourhoodId={Id})", evt.NeighbourhoodId);
        var patterns = await _policy.GetPatternsForNeighbourhoodAsync(evt.NeighbourhoodId, ct);
        foreach (var pattern in patterns)
        {
            await _cache.InvalidateAsync(pattern, ct);
            _logger.LogDebug("Invalidated pattern {Pattern} for neighbourhood {Id}", pattern, evt.NeighbourhoodId);
        }
    }

    private async Task HandleCacheInvalidationRequested(CacheInvalidationRequested evt, CancellationToken ct)
    {
        var pattern = _policy.ValidatePattern(evt.KeyPattern);
        if (pattern is null)
        {
            _logger.LogWarning("Rejected CacheInvalidationRequested with untrusted pattern: {Pattern}", evt.KeyPattern);
            return;
        }
        _logger.LogInformation("Cache invalidation requested for pattern {Pattern}", pattern);
        await _cache.InvalidateAsync(pattern, ct);
    }
}
