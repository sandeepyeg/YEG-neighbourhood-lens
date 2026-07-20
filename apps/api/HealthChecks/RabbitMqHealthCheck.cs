using Microsoft.Extensions.Diagnostics.HealthChecks;
using YegLens.Application.Interfaces;

namespace YegLens.Api.HealthChecks;

public class RabbitMqHealthCheck : IHealthCheck
{
    private readonly IMessageBus _messageBus;

    public RabbitMqHealthCheck(IMessageBus messageBus) => _messageBus = messageBus;

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_messageBus.IsConnected
            ? HealthCheckResult.Healthy("RabbitMQ connection is alive")
            : HealthCheckResult.Unhealthy("RabbitMQ is disconnected"));
    }
}
