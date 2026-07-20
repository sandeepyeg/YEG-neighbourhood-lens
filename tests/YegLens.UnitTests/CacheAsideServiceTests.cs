using Microsoft.Extensions.Logging.Abstractions;
using YegLens.Application.Interfaces;
using YegLens.Infrastructure.Caching;

namespace YegLens.UnitTests;

public class CacheAsideServiceTests
{
    private sealed class InMemoryFakeCache : ICacheService
    {
        public Dictionary<string, object> Store { get; } = new();
        public bool ThrowOnGet { get; set; }
        public bool ThrowOnSet { get; set; }

        public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
        {
            if (ThrowOnGet) throw new InvalidOperationException("Simulated cache failure");
            if (Store.TryGetValue(key, out var value) && value is T typedValue)
                return Task.FromResult<T?>(typedValue);
            return Task.FromResult<T?>(default);
        }

        public Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default)
        {
            if (ThrowOnSet) throw new InvalidOperationException("Simulated cache failure");
            Store[key] = value!;
            return Task.CompletedTask;
        }

        public Task InvalidateAsync(string keyPattern, CancellationToken cancellationToken = default)
        {
            var keysToRemove = Store.Keys
                .Where(k => keyPattern == "*" || (keyPattern.EndsWith("*") && k.StartsWith(keyPattern.TrimEnd('*'))))
                .ToList();
            foreach (var key in keysToRemove)
                Store.Remove(key);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task GetOrCreateWithStatus_Hit_ReturnsCachedValueAndDoesNotCallFactory()
    {
        var fakeCache = new InMemoryFakeCache();
        const string key = "test:key";
        const string cachedValue = "cached-data";
        fakeCache.Store[key] = cachedValue;

        var service = new CacheAsideService(fakeCache, NullLogger<CacheAsideService>.Instance);
        var factoryCallCount = 0;

        var (result, fromCache) = await service.GetOrCreateWithStatusAsync(
            key,
            _ => { factoryCallCount++; return Task.FromResult("factory-data"); },
            TimeSpan.FromMinutes(10));

        Assert.Equal(cachedValue, result);
        Assert.True(fromCache);
        Assert.Equal(0, factoryCallCount);
    }

    [Fact]
    public async Task GetOrCreateWithStatus_Miss_CallsFactoryAndWritesCache()
    {
        var fakeCache = new InMemoryFakeCache();
        const string key = "test:key";
        const string factoryResult = "factory-data";

        var service = new CacheAsideService(fakeCache, NullLogger<CacheAsideService>.Instance);
        var factoryCallCount = 0;

        var (result, fromCache) = await service.GetOrCreateWithStatusAsync(
            key,
            _ => { factoryCallCount++; return Task.FromResult(factoryResult); },
            TimeSpan.FromMinutes(10));

        Assert.Equal(factoryResult, result);
        Assert.False(fromCache);
        Assert.Equal(1, factoryCallCount);
        Assert.True(fakeCache.Store.ContainsKey(key));
        Assert.Equal(factoryResult, fakeCache.Store[key]);
    }

    [Fact]
    public async Task GetOrCreateWithStatus_CacheReadFailure_FallsBackToFactory()
    {
        var fakeCache = new InMemoryFakeCache { ThrowOnGet = true };
        const string key = "test:key";
        const string factoryResult = "factory-data";

        var service = new CacheAsideService(fakeCache, NullLogger<CacheAsideService>.Instance);
        var factoryCallCount = 0;

        var (result, fromCache) = await service.GetOrCreateWithStatusAsync(
            key,
            _ => { factoryCallCount++; return Task.FromResult(factoryResult); },
            TimeSpan.FromMinutes(10));

        Assert.Equal(factoryResult, result);
        Assert.False(fromCache);
        Assert.Equal(1, factoryCallCount);
    }

    [Fact]
    public async Task GetOrCreateWithStatus_CacheWriteFailure_StillReturnsFactoryResult()
    {
        var fakeCache = new InMemoryFakeCache { ThrowOnSet = true };
        const string key = "test:key";
        const string factoryResult = "factory-data";

        var service = new CacheAsideService(fakeCache, NullLogger<CacheAsideService>.Instance);

        var (result, fromCache) = await service.GetOrCreateWithStatusAsync(
            key,
            _ => Task.FromResult(factoryResult),
            TimeSpan.FromMinutes(10));

        Assert.Equal(factoryResult, result);
        Assert.False(fromCache);
    }
}
