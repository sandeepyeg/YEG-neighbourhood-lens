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
    private readonly INeighbourhoodSummaryGenerator _summaryGenerator;
    private readonly ILogger<AggregationService> _logger;

    public AggregationService(
        YegLensDbContext db,
        IMessageBus messageBus,
        INeighbourhoodSummaryGenerator summaryGenerator,
        ILogger<AggregationService> logger)
    {
        _db = db;
        _messageBus = messageBus;
        _summaryGenerator = summaryGenerator;
        _logger = logger;
    }

    public async Task RebuildAllAsync(bool generateSummaries, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting metric recalculation");

        var neighbourhoods = await _db.Neighbourhoods
            .Where(n => n.IsResidential)
            .ToListAsync(cancellationToken);

        // Fetch all existing metrics and percentiles to avoid N+1 queries
        var existingMetrics = await _db.NeighbourhoodCurrentMetrics
            .ToDictionaryAsync(m => m.NeighbourhoodId, m => m, cancellationToken);

        var existingPercentiles = await _db.NeighbourhoodPercentiles
            .ToDictionaryAsync(p => p.NeighbourhoodId, p => p, cancellationToken);

        // Ensure metrics records exist
        foreach (var n in neighbourhoods)
        {
            if (!existingMetrics.TryGetValue(n.Id, out var existing))
            {
                var newMetric = NeighbourhoodCurrentMetric.Create(n.Id);
                _db.NeighbourhoodCurrentMetrics.Add(newMetric);
                existingMetrics[n.Id] = newMetric;
            }

            if (!existingPercentiles.TryGetValue(n.Id, out var existingPercentile))
            {
                var newPercentile = NeighbourhoodPercentile.Create(n.Id);
                _db.NeighbourhoodPercentiles.Add(newPercentile);
                existingPercentiles[n.Id] = newPercentile;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        // Calculate percentiles
        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);

        var parksValues = metrics.Select(m => (double)m.ParksCount).OrderBy(v => v).ToList();
        var playgroundsValues = metrics.Select(m => (double)m.PlaygroundsCount).OrderBy(v => v).ToList();
        var accessiblePlaygroundsValues = metrics.Select(m => (double)m.AccessiblePlaygroundsCount).OrderBy(v => v).ToList();
        var transitValues = metrics.Select(m => m.TransitStopsPerSqKm).OrderBy(v => v).ToList();

        // Fetch all assessment aggregates once and group by NeighbourhoodId to get the latest year's assessment
        var allAssessments = await _db.PropertyAssessmentAggregates.ToListAsync(cancellationToken);
        var assessmentsByNbh = allAssessments
            .GroupBy(a => a.NeighbourhoodId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(a => a.AssessmentYear).FirstOrDefault()
            );

        var latestAssessments = assessmentsByNbh.Values
            .Where(assessment => assessment != null)
            .Cast<PropertyAssessmentAggregate>()
            .ToList();
        var assessmentValues = latestAssessments
            .Select(a => (double)a.MedianAssessedValue).OrderBy(v => v).ToList();
        var yearBuiltValues = latestAssessments
            .Where(a => a.MedianYearBuilt.HasValue)
            .Select(a => (double)a.MedianYearBuilt!.Value).OrderBy(v => v).ToList();

        var buildingPermitValues = metrics.Select(m => (double)m.BuildingPermits12Months).OrderBy(v => v).ToList();
        var activeDisruptionsValues = metrics.Select(m => (double)m.ActiveDisruptionCount).OrderBy(v => v).ToList();

        var recreationValues = metrics.Select(m => (double)m.RecreationFacilityCount).OrderBy(v => v).ToList();
        var sprayParkValues = metrics.Select(m => (double)m.SprayParkCount).OrderBy(v => v).ToList();
        var sportsFieldValues = metrics.Select(m => (double)m.SportsFieldCount).OrderBy(v => v).ToList();
        var transitPlusLrtValues = metrics.Select(m => m.TransitStopsPerSqKm + (double)m.LrtStationCount).OrderBy(v => v).ToList();
        var bikeRouteValues = metrics.Select(m => m.BikeRouteLengthKm).OrderBy(v => v).ToList();
        var treeDensityValues = metrics.Select(m => m.TreesPerSquareKm).OrderBy(v => v).ToList();
        var naturalizedValues = metrics.Select(m => m.NaturalizedAreaPercentage).OrderBy(v => v).ToList();
        var offLeashValues = metrics.Select(m => (double)m.OffLeashAreaCount).OrderBy(v => v).ToList();
        var accessibleAmenityValues = metrics.Select(m => (double)m.AccessibleAmenityCount).OrderBy(v => v).ToList();

        foreach (var n in neighbourhoods)
        {
            existingMetrics.TryGetValue(n.Id, out var metric);
            existingPercentiles.TryGetValue(n.Id, out var percentile);

            if (metric == null || percentile == null) continue;

            assessmentsByNbh.TryGetValue(n.Id, out var assessment);

            percentile.ParksPercentile = PercentileRank(parksValues, metric.ParksCount);
            percentile.PlaygroundsPercentile = PercentileRank(playgroundsValues, metric.PlaygroundsCount);
            percentile.AccessiblePlaygroundsPercentile = PercentileRank(accessiblePlaygroundsValues, metric.AccessiblePlaygroundsCount);
            percentile.TransitStopsPerSqKmPercentile = PercentileRank(transitValues, metric.TransitStopsPerSqKm);
            percentile.MedianAssessedValuePercentile = assessment != null
                ? PercentileRank(assessmentValues, (double)assessment.MedianAssessedValue) : 0.5;
            percentile.MedianYearBuiltPercentile = assessment != null && assessment.MedianYearBuilt.HasValue
                ? PercentileRank(yearBuiltValues, (double)assessment.MedianYearBuilt.Value) : 0.5;
            percentile.BuildingPermits12MonthsPercentile = PercentileRank(buildingPermitValues, metric.BuildingPermits12Months);
            percentile.ActiveDisruptionsPercentile = PercentileRank(activeDisruptionsValues, metric.ActiveDisruptionCount);
            percentile.RecreationFacilityPercentile = PercentileRank(recreationValues, metric.RecreationFacilityCount);
            percentile.SprayParkPercentile = PercentileRank(sprayParkValues, metric.SprayParkCount);
            percentile.SportsFieldPercentile = PercentileRank(sportsFieldValues, metric.SportsFieldCount);
            percentile.TransitStopsPlusLrtPercentile = PercentileRank(transitPlusLrtValues,
                metric.TransitStopsPerSqKm + metric.LrtStationCount);
            percentile.BikeRoutePercentile = PercentileRank(bikeRouteValues, metric.BikeRouteLengthKm);
            percentile.TreeDensityPercentile = PercentileRank(treeDensityValues, metric.TreesPerSquareKm);
            percentile.NaturalizedAreaPercentile = PercentileRank(naturalizedValues, metric.NaturalizedAreaPercentage);
            percentile.OffLeashPercentile = PercentileRank(offLeashValues, metric.OffLeashAreaCount);
            percentile.AccessibleAmenityPercentile = PercentileRank(accessibleAmenityValues, metric.AccessibleAmenityCount);
            percentile.CalculatedUtc = DateTime.UtcNow;

            await _messageBus.PublishAsync(
                new NeighbourhoodMetricsChanged(n.Id, metric.MetricsVersion),
                cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);

        if (generateSummaries)
        {
            await GenerateMissingSummariesAsync(
                neighbourhoods,
                existingMetrics,
                assessmentsByNbh,
                cancellationToken);
        }

        _logger.LogInformation("Metric recalculation complete for {Count} neighbourhoods", neighbourhoods.Count);
    }

    private async Task GenerateMissingSummariesAsync(
        List<Neighbourhood> neighbourhoods,
        Dictionary<Guid, NeighbourhoodCurrentMetric> metricsByNeighbourhood,
        Dictionary<Guid, PropertyAssessmentAggregate?> assessmentsByNeighbourhood,
        CancellationToken cancellationToken)
    {
        var existingSummaries = await _db.NeighbourhoodSummaries
            .ToListAsync(cancellationToken);
        var existingAiSummaryKeys = existingSummaries
            .Where(summary => summary.IsAiGenerated)
            .Select(summary => (summary.NeighbourhoodId, summary.MetricsVersion))
            .ToHashSet();

        foreach (var neighbourhood in neighbourhoods)
        {
            if (!metricsByNeighbourhood.TryGetValue(neighbourhood.Id, out var metric))
                continue;

            if (existingAiSummaryKeys.Contains((neighbourhood.Id, metric.MetricsVersion)))
                continue;

            var staleDeterministicSummaries = existingSummaries
                .Where(summary =>
                    summary.NeighbourhoodId == neighbourhood.Id &&
                    summary.MetricsVersion == metric.MetricsVersion &&
                    !summary.IsAiGenerated);
            _db.NeighbourhoodSummaries.RemoveRange(staleDeterministicSummaries);

            assessmentsByNeighbourhood.TryGetValue(neighbourhood.Id, out var assessment);
            var input = new NeighbourhoodSummaryInput(
                neighbourhood.Name,
                DateTime.UtcNow.ToString("yyyy-MM-dd"),
                new HousingInput(
                    assessment?.MedianAssessedValue ?? 0,
                    assessment?.MedianYearBuilt ?? 0),
                new AmenitiesInput(
                    metric.ParksCount,
                    metric.PlaygroundsCount,
                    metric.AccessiblePlaygroundsCount,
                    metric.TransitStopsPerSqKm),
                new DevelopmentInput(
                    metric.BuildingPermits12Months,
                    "stable"),
                new DisruptionsInput(metric.ActiveDisruptionCount),
                new List<ServiceRequestInput>());

            var result = await _summaryGenerator.GenerateAsync(input, cancellationToken);
            _db.NeighbourhoodSummaries.Add(NeighbourhoodSummary.Create(
                neighbourhood.Id,
                metric.MetricsVersion,
                result.Overview,
                JoinList(result.Strengths),
                JoinList(result.Tradeoffs),
                JoinList(result.RecentChanges),
                JoinList(result.VerificationItems),
                result.DataLimitations,
                result.IsAiGenerated));
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private static string JoinList(IEnumerable<string> values) =>
        string.Join("|||", values.Where(value => !string.IsNullOrWhiteSpace(value)));

    private static double PercentileRank(List<double> sorted, double value)
    {
        if (sorted.Count == 0) return 0.5;
        var rank = sorted.Count(v => v < value);
        return (double)rank / sorted.Count;
    }

}
