using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Domain.Events;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class AggregationService
{
    private readonly YegLensDbContext _db;
    private readonly IMessageBus _messageBus;
    private readonly ILogger<AggregationService> _logger;

    public AggregationService(YegLensDbContext db, IMessageBus messageBus, ILogger<AggregationService> logger)
    {
        _db = db;
        _messageBus = messageBus;
        _logger = logger;
    }

    public async Task RebuildAllAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting metric recalculation");

        var neighbourhoods = await _db.Neighbourhoods
            .Where(n => n.IsResidential)
            .ToListAsync(cancellationToken);

        // Ensure metrics records exist
        foreach (var n in neighbourhoods)
        {
            var existing = await _db.NeighbourhoodCurrentMetrics
                .FirstOrDefaultAsync(m => m.NeighbourhoodId == n.Id, cancellationToken);

            if (existing == null)
            {
                _db.NeighbourhoodCurrentMetrics.Add(NeighbourhoodCurrentMetric.Create(n.Id));
            }

            var existingPercentile = await _db.NeighbourhoodPercentiles
                .FirstOrDefaultAsync(p => p.NeighbourhoodId == n.Id, cancellationToken);

            if (existingPercentile == null)
            {
                _db.NeighbourhoodPercentiles.Add(NeighbourhoodPercentile.Create(n.Id));
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        // Calculate percentiles
        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);

        foreach (var metric in metrics)
        {
            metric.ParksCount = CalculatePercentile(metrics, m => m.ParksCount, metric.ParksCount);
        }

        // For percentiles, we'd calculate for each neighbourhood relative to all others
        var parksValues = metrics.Select(m => (double)m.ParksCount).OrderBy(v => v).ToList();
        var playgroundsValues = metrics.Select(m => (double)m.PlaygroundsCount).OrderBy(v => v).ToList();
        var transitValues = metrics.Select(m => m.TransitStopsPerSqKm).OrderBy(v => v).ToList();
        var assessmentValues = (await _db.PropertyAssessmentAggregates.ToListAsync(cancellationToken))
            .Select(a => (double)a.MedianAssessedValue).OrderBy(v => v).ToList();
        var yearBuiltValues = (await _db.PropertyAssessmentAggregates.ToListAsync(cancellationToken))
            .Where(a => a.MedianYearBuilt.HasValue)
            .Select(a => (double)a.MedianYearBuilt!.Value).OrderBy(v => v).ToList();
        var buildingPermitValues = metrics.Select(m => (double)m.BuildingPermits12Months).OrderBy(v => v).ToList();
        var activeDisruptionsValues = metrics.Select(m => (double)m.ActiveDisruptionCount).OrderBy(v => v).ToList();

        foreach (var n in neighbourhoods)
        {
            var metric = metrics.FirstOrDefault(m => m.NeighbourhoodId == n.Id);
            var percentile = await _db.NeighbourhoodPercentiles
                .FirstOrDefaultAsync(p => p.NeighbourhoodId == n.Id, cancellationToken);

            if (metric == null || percentile == null) continue;

            var assessment = await _db.PropertyAssessmentAggregates
                .OrderByDescending(a => a.AssessmentYear)
                .FirstOrDefaultAsync(a => a.NeighbourhoodId == n.Id, cancellationToken);

            percentile.ParksPercentile = PercentileRank(parksValues, metric.ParksCount);
            percentile.PlaygroundsPercentile = PercentileRank(playgroundsValues, metric.PlaygroundsCount);
            percentile.TransitStopsPerSqKmPercentile = PercentileRank(transitValues, metric.TransitStopsPerSqKm);
            percentile.MedianAssessedValuePercentile = assessment != null
                ? PercentileRank(assessmentValues, (double)assessment.MedianAssessedValue) : 0.5;
            percentile.MedianYearBuiltPercentile = assessment != null && assessment.MedianYearBuilt.HasValue
                ? PercentileRank(yearBuiltValues, (double)assessment.MedianYearBuilt.Value) : 0.5;
            percentile.BuildingPermits12MonthsPercentile = PercentileRank(buildingPermitValues, metric.BuildingPermits12Months);
            percentile.ActiveDisruptionsPercentile = PercentileRank(activeDisruptionsValues, metric.ActiveDisruptionCount);
            percentile.CalculatedUtc = DateTime.UtcNow;

            await _messageBus.PublishAsync(
                new NeighbourhoodMetricsChanged(n.Id, metric.MetricsVersion),
                cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Metric recalculation complete for {Count} neighbourhoods", neighbourhoods.Count);
    }

    private static double PercentileRank(List<double> sorted, double value)
    {
        if (sorted.Count == 0) return 0.5;
        var rank = sorted.Count(v => v < value);
        return (double)rank / sorted.Count;
    }

    private static int CalculatePercentile<T>(List<T> items, Func<T, int> selector, int value)
    {
        return value; // Pass through — actual percentile stored in NeighbourhoodPercentile
    }
}
