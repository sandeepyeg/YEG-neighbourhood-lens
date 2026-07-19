using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class HistoricalAssessmentImporter : BaseImporter
{
    private readonly YegLensDbContext _db;

    public HistoricalAssessmentImporter(
        ISocrataClient socrata,
        ILogger<HistoricalAssessmentImporter> logger,
        IMessageBus messageBus,
        YegLensDbContext db)
        : base(socrata, logger, messageBus)
    {
        _db = db;
    }

    public override string DatasetKey => "historical_assessments";

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var neighbourhoods = await _db.Neighbourhoods
            .Where(n => n.IsResidential)
            .ToListAsync(cancellationToken);

        var nbhByName = neighbourhoods.ToDictionary(
            n => n.Name.ToLowerInvariant().Trim(),
            n => n.Id);

        // Grouping key: (NeighbourhoodId, Year) -> list of values / list of yearbuilts / garage count
        var valuesMap = new Dictionary<(Guid nbhId, int year), List<decimal>>();
        var yearBuiltMap = new Dictionary<(Guid nbhId, int year), List<int>>();
        var garageMap = new Dictionary<(Guid nbhId, int year), int>();

        var fetched = 0;
        var rejected = 0;

        var limitEnv = Environment.GetEnvironmentVariable("LIMIT_DEV_IMPORTS");
        var limitImports = limitEnv != null && limitEnv.Equals("true", StringComparison.OrdinalIgnoreCase);
        var query = limitImports ? "$where=assessment_year >= '2023'" : null;

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 10000, cancellationToken, query))
        {

            var records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();
            fetched += records.Count;

            foreach (var record in records)
            {
                try
                {
                    var nbhName = record.TryGetProperty("neighbourhood_name", out var n)
                        ? n.GetString() : null;
                    if (string.IsNullOrWhiteSpace(nbhName)) { rejected++; continue; }

                    var normalizedName = nbhName.ToLowerInvariant().Trim();
                    if (!nbhByName.TryGetValue(normalizedName, out var nbhId)) continue;

                    var yearStr = record.TryGetProperty("assessment_year", out var yr)
                        ? yr.GetString() : null;
                    if (yearStr == null || !int.TryParse(yearStr, out var year)) { rejected++; continue; }

                    var valStr = record.TryGetProperty("assessed_value", out var v)
                        ? v.GetString() : null;
                    if (valStr == null || !decimal.TryParse(valStr.Replace(",", "").Replace("$", ""), out var val)) { rejected++; continue; }

                    var key = (nbhId, year);

                    if (!valuesMap.ContainsKey(key)) valuesMap[key] = new();
                    valuesMap[key].Add(val);

                    // Year Built
                    if (record.TryGetProperty("year_built", out var yb) && yb.ValueKind != JsonValueKind.Null)
                    {
                        var ybStr = yb.GetString();
                        if (ybStr != null && int.TryParse(ybStr, out var yearBuilt))
                        {
                            if (!yearBuiltMap.ContainsKey(key)) yearBuiltMap[key] = new();
                            yearBuiltMap[key].Add(yearBuilt);
                        }
                    }

                    // Garage
                    if (record.TryGetProperty("garage", out var grg) && grg.ValueKind != JsonValueKind.Null)
                    {
                        if (grg.GetString() == "Y")
                        {
                            garageMap[key] = garageMap.GetValueOrDefault(key, 0) + 1;
                        }
                    }
                }
                catch { rejected++; }
            }
        }

        var existingAggregates = await _db.PropertyAssessmentAggregates
            .ToDictionaryAsync(a => (a.NeighbourhoodId, a.AssessmentYear), cancellationToken);

        var inserted = 0;
        foreach (var (key, values) in valuesMap)
        {
            if (values.Count == 0) continue;

            var sorted = values.OrderBy(v => v).ToList();
            var median = sorted.Count % 2 == 0
                ? (sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) / 2
                : sorted[sorted.Count / 2];
            var lowerQuartile = sorted[sorted.Count / 4];
            var upperQuartile = sorted[sorted.Count * 3 / 4];

            int? medianYearBuilt = null;
            if (yearBuiltMap.TryGetValue(key, out var ybList) && ybList.Count > 0)
            {
                var sortedYears = ybList.OrderBy(y => y).ToList();
                medianYearBuilt = sortedYears[sortedYears.Count / 2];
            }

            var garageCount = garageMap.GetValueOrDefault(key, 0);
            var garagePct = (double)garageCount / values.Count * 100;

            if (existingAggregates.TryGetValue((key.nbhId, key.year), out var existing))
            {
                existing.FillMissingDetails(
                    medianYearBuilt,
                    garagePct,
                    null,
                    null,
                    null,
                    values.Count);
            }
            else
            {
                var aggregate = PropertyAssessmentAggregate.Create(
                    key.nbhId, key.year, values.Count, median,
                    lowerQuartile, upperQuartile, medianYearBuilt, garagePct,
                    null, null, null, values.Count);
                _db.PropertyAssessmentAggregates.Add(aggregate);
                inserted++;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, 0, rejected);
    }
}
