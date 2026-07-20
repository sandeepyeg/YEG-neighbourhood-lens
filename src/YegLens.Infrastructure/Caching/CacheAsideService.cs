using System.Diagnostics;
using Microsoft.Extensions.Logging;
using YegLens.Application.Interfaces;

namespace YegLens.Infrastructure.Caching;

public class CacheAsideService : ICacheAsideService
{
    private readonly ICacheService _cache;
    private readonly ILogger<CacheAsideService> _logger;

    public CacheAsideService(ICacheService cache, ILogger<CacheAsideService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan ttl,
        CancellationToken cancellationToken = default)
    {
        var (result, _) = await GetOrCreateWithStatusAsync(key, factory, ttl, cancellationToken);
        return result;
    }

    public async Task<(T Result, bool FromCache)> GetOrCreateWithStatusAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan ttl,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var sw = Stopwatch.StartNew();
            var cached = await _cache.GetAsync<T>(key, cancellationToken);
            sw.Stop();
            if (cached is not null)
            {
                _logger.LogDebug("Cache HIT {Key} ({Duration}ms)", key, sw.ElapsedMilliseconds);
                return (cached, true);
            }
            _logger.LogDebug("Cache MISS {Key} ({Duration}ms)", key, sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cache read failed for {Key}, falling back to factory", key);
        }

        var result = await factory(cancellationToken);

        try
        {
            await _cache.SetAsync(key, result, ttl, cancellationToken);
            _logger.LogDebug("Cache SET {Key}", key);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cache write failed for {Key}", key);
        }

        return (result, false);
    }
}
