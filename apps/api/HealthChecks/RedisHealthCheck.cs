using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace YegLens.Api.HealthChecks;

public class RedisHealthCheck : IHealthCheck
{
    private readonly IConnectionMultiplexer _redis;

    public RedisHealthCheck(IConnectionMultiplexer redis)
    {
        _redis = redis;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var db = _redis.GetDatabase();
            var result = await db.PingAsync();
            return result > TimeSpan.Zero
                ? HealthCheckResult.Healthy("Redis is responsive")
                : HealthCheckResult.Degraded("Redis ping returned zero latency");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Redis is unavailable", ex);
        }
    }
}
