using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class PropertyAssessmentImporter : BaseImporter
{
    private readonly YegLensDbContext _db;

    public PropertyAssessmentImporter(
        ISocrataClient socrata,
        ILogger<PropertyAssessmentImporter> logger,
        IMessageBus messageBus,
        YegLensDbContext db)
        : base(socrata, logger, messageBus)
    {
        _db = db;
    }

    public override string DatasetKey => "current_assessments";

    protected override bool ValidateColumns(SocrataMetadata metadata, params string[] required)
    {
        // Current assessment dataset IDs
        var keyColumns = metadata.Columns.Select(c => c.Name).ToHashSet();
        if (!keyColumns.Contains("neighbourhood_id"))
            throw new InvalidOperationException("Missing neighbourhood_id column");
        if (!keyColumns.Contains("assessed_value"))
            throw new InvalidOperationException("Missing assessed_value column");
        return true;
    }

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var neighbourhoods = await _db.Neighbourhoods
            .Where(n => n.IsResidential)
            .ToDictionaryAsync(n => n.CityNeighbourhoodId, n => n, cancellationToken);

        var recordsByNbh = new Dictionary<string, List<decimal>>();
        var yearBuiltByNbh = new Dictionary<string, List<int>>();
        var garageByNbh = new Dictionary<string, int>();
        var fetched = 0;
        var rejected = 0;

        var env = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production";
        var isDev = env.Equals("Development", StringComparison.OrdinalIgnoreCase);
        var pageCount = 0;

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 5000, cancellationToken))
        {
            pageCount++;
            if (isDev && pageCount > 10) break;

            var records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();
            fetched += records.Count;

            foreach (var record in records)
            {
                try
                {
                    var nbhId = record.GetProperty("neighbourhood_id").GetString()!;
                    if (!neighbourhoods.ContainsKey(nbhId)) continue;

                    var valueStr = record.GetProperty("assessed_value").GetString();
                    if (string.IsNullOrWhiteSpace(valueStr)) { rejected++; continue; }

                    var value = decimal.Parse(valueStr.Replace(",", "").Replace("$", ""));
                    if (value <= 0) { rejected++; continue; }

                    if (!recordsByNbh.ContainsKey(nbhId))
                        recordsByNbh[nbhId] = new();
                    recordsByNbh[nbhId].Add(value);

                    // Garage
                    if (record.TryGetProperty("garage", out var garage) && garage.ValueKind != JsonValueKind.Null)
                    {
                        if (!garageByNbh.ContainsKey(nbhId)) garageByNbh[nbhId] = 0;
                        if (garage.GetString() == "Y") garageByNbh[nbhId]++;
                    }
                }
                catch { rejected++; }
            }
        }

        // Aggregate and persist
        var currentYear = DateTime.UtcNow.Year;
        var existing = await _db.PropertyAssessmentAggregates
            .Where(a => a.AssessmentYear == currentYear)
            .ToListAsync(cancellationToken);
        _db.PropertyAssessmentAggregates.RemoveRange(existing);
        await _db.SaveChangesAsync(cancellationToken);

        var inserted = 0;
        foreach (var (nbhId, values) in recordsByNbh)
        {
            if (values.Count == 0) continue;

            var sorted = values.OrderBy(v => v).ToList();
            var median = sorted.Count % 2 == 0
                ? (sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) / 2
                : sorted[sorted.Count / 2];
            var lowerQuartile = sorted[sorted.Count / 4];
            var upperQuartile = sorted[sorted.Count * 3 / 4];
            var garageCount = garageByNbh.GetValueOrDefault(nbhId, 0);
            var garagePct = values.Count > 0 ? (double)garageCount / values.Count * 100 : 0;

            var nbh = neighbourhoods[nbhId];
            var aggregate = PropertyAssessmentAggregate.Create(
                nbh.Id, currentYear, values.Count, median,
                lowerQuartile, upperQuartile, null, garagePct,
                null, null, null, fetched);

            _db.PropertyAssessmentAggregates.Add(aggregate);
            inserted++;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, 0, rejected);
    }
}
