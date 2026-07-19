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

    protected override bool RequiresUsableRecords => true;

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var neighbourhoods = await _db.Neighbourhoods
            .Where(n => n.IsResidential)
            .ToListAsync(cancellationToken);

        var nbhByName = neighbourhoods.ToDictionary(
            n => n.Name.ToLowerInvariant().Trim(),
            n => n.Id);

        var rows = new Dictionary<(Guid nbhId, int year), HistoricalAssessmentRow>();

        var fetched = 0;
        var rejected = 0;

        var limitEnv = Environment.GetEnvironmentVariable("LIMIT_DEV_IMPORTS");
        var limitImports = limitEnv == null || limitEnv.Equals("true", StringComparison.OrdinalIgnoreCase);
        var query =
            "$select=neighbourhood_name, assessment_year, median(assessed_value) as median_value, " +
            "median(year_built) as median_year_built, count(*) as record_count" +
            (limitImports ? "&$where=assessment_year >= 2023" : "") +
            "&$group=neighbourhood_name, assessment_year";

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 10000, cancellationToken, query))
        {

            var records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();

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

                    var valStr = record.TryGetProperty("median_value", out var v)
                        ? v.GetString() : null;
                    if (valStr == null || !decimal.TryParse(valStr.Replace(",", "").Replace("$", ""), out var val)) { rejected++; continue; }

                    int? medianYearBuilt = null;
                    var ybStr = record.TryGetProperty("median_year_built", out var yb) ? yb.GetString() : null;
                    if (!string.IsNullOrWhiteSpace(ybStr) && int.TryParse(ybStr, out var yearBuilt))
                        medianYearBuilt = yearBuilt;

                    var recordCount = 0;
                    var countStr = record.TryGetProperty("record_count", out var count) ? count.GetString() : null;
                    if (!string.IsNullOrWhiteSpace(countStr) && int.TryParse(countStr, out var parsedCount))
                        recordCount = parsedCount;

                    rows[(nbhId, year)] = new HistoricalAssessmentRow(val, medianYearBuilt, recordCount);
                    fetched += recordCount;
                }
                catch { rejected++; }
            }
        }

        var existingAggregates = await _db.PropertyAssessmentAggregates
            .ToDictionaryAsync(a => (a.NeighbourhoodId, a.AssessmentYear), cancellationToken);

        var inserted = 0;
        var updated = 0;
        foreach (var (key, row) in rows)
        {
            if (existingAggregates.TryGetValue((key.nbhId, key.year), out var existing))
            {
                existing.FillMissingDetails(
                    row.MedianYearBuilt,
                    null,
                    null,
                    null,
                    null,
                    row.RecordCount);
                updated++;
            }
            else
            {
                var aggregate = PropertyAssessmentAggregate.Create(
                    key.nbhId, key.year, row.RecordCount, row.MedianValue,
                    row.MedianValue, row.MedianValue, row.MedianYearBuilt, null,
                    null, null, null, row.RecordCount);
                _db.PropertyAssessmentAggregates.Add(aggregate);
                inserted++;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, updated, rejected);
    }

    private sealed record HistoricalAssessmentRow(
        decimal MedianValue,
        int? MedianYearBuilt,
        int RecordCount);
}
