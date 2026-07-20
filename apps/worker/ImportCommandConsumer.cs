using System.Diagnostics;
using YegLens.Application.Interfaces;
using YegLens.Domain.Events;

namespace YegLens.Worker;

public class ImportCommandConsumer : BackgroundService
{
    private readonly IMessageBus _messageBus;
    private readonly IImportOrchestrator _orchestrator;
    private readonly ILogger<ImportCommandConsumer> _logger;

    private static readonly string[] RoutingKeys =
    [
        nameof(ImportDatasetRequested),
        nameof(ImportAllDatasetsRequested),
        nameof(AggregationRebuildRequested)
    ];

    public ImportCommandConsumer(
        IMessageBus messageBus,
        IImportOrchestrator orchestrator,
        ILogger<ImportCommandConsumer> logger)
    {
        _messageBus = messageBus;
        _orchestrator = orchestrator;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ImportCommandConsumer starting");

        await _messageBus.SubscribeAsync(
            "yeglens.import.commands",
            RoutingKeys,
            DispatchAsync,
            stoppingToken);

        _logger.LogInformation("ImportCommandConsumer ready");
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private Task DispatchAsync(MessageContext ctx, CancellationToken ct)
    {
        return ctx.RoutingKey switch
        {
            nameof(ImportDatasetRequested) => HandleImportDatasetRequested(ctx.Deserialize<ImportDatasetRequested>(), ct),
            nameof(ImportAllDatasetsRequested) => HandleImportAllRequested(ctx.Deserialize<ImportAllDatasetsRequested>(), ct),
            nameof(AggregationRebuildRequested) => HandleAggregationRebuildRequested(ctx.Deserialize<AggregationRebuildRequested>(), ct),
            _ => throw new InvalidOperationException($"Unsupported routing key: {ctx.RoutingKey}")
        };
    }

    private async Task HandleImportDatasetRequested(ImportDatasetRequested cmd, CancellationToken ct)
    {
        _logger.LogInformation("Received ImportDatasetRequested for {Key} (correlationId={CorrelationId})",
            cmd.DatasetKey, cmd.CorrelationId);

        var sw = Stopwatch.StartNew();
        var succeeded = await _orchestrator.RunImportAsync(cmd.DatasetKey, ct);
        sw.Stop();

        _logger.LogInformation("ImportDatasetRequested for {Key} completed: succeeded={Succeeded}, duration={Duration}ms",
            cmd.DatasetKey, succeeded, sw.ElapsedMilliseconds);
    }

    private async Task HandleImportAllRequested(ImportAllDatasetsRequested cmd, CancellationToken ct)
    {
        _logger.LogInformation("Received ImportAllDatasetsRequested (correlationId={CorrelationId})", cmd.CorrelationId);
        var sw = Stopwatch.StartNew();
        await _orchestrator.RunAllImportsAsync(ct);
        await _orchestrator.RebuildAggregatesAsync(generateSummaries: true, ct);
        sw.Stop();
        _logger.LogInformation("ImportAllDatasetsRequested completed: duration={Duration}ms", sw.ElapsedMilliseconds);
    }

    private async Task HandleAggregationRebuildRequested(AggregationRebuildRequested cmd, CancellationToken ct)
    {
        _logger.LogInformation("Received AggregationRebuildRequested (correlationId={CorrelationId})", cmd.CorrelationId);
        var sw = Stopwatch.StartNew();
        await _orchestrator.RebuildAggregatesAsync(cmd.GenerateSummaries, ct);
        sw.Stop();
        _logger.LogInformation("AggregationRebuildRequested completed: duration={Duration}ms", sw.ElapsedMilliseconds);
    }
}
