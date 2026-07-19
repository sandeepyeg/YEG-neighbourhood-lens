using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class ServiceRequestImporter : BaseImporter
{
    private readonly YegLensDbContext _db;

    public ServiceRequestImporter(
        ISocrataClient socrata,
        ILogger<ServiceRequestImporter> logger,
        IMessageBus messageBus,
        YegLensDbContext db)
        : base(socrata, logger, messageBus)
    {
        _db = db;
    }

    public override string DatasetKey => "311_requests";

    protected override bool RequiresUsableRecords => true;

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var fetched = 0;
        var rejected = 0;
        var inserted = 0;

        var aggregates = new Dictionary<(string NeighbourhoodId, int Year, int Month, string Category), int>();

        var neighbourhoods = await _db.Neighbourhoods
            .Where(n => n.IsResidential)
            .ToDictionaryAsync(n => n.CityNeighbourhoodId, n => n.Id, cancellationToken);

        var limitImports = Environment.GetEnvironmentVariable("LIMIT_DEV_IMPORTS")?.Equals("true", StringComparison.OrdinalIgnoreCase) == true;
        var query =
            "$select=neighbourhood_id, year, month_number, service_category, count(*) as request_count" +
            (limitImports ? $"&$where=year = {DateTime.UtcNow.Year}" : "") +
            "&$group=neighbourhood_id, year, month_number, service_category";

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 5000, cancellationToken, query))
        {

            var records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();
            foreach (var record in records)
            {
                try
                {
                    var nbhId = record.TryGetProperty("neighbourhood_id", out var nid) ? nid.GetString() : null;
                    if (nbhId == null || !neighbourhoods.ContainsKey(nbhId)) { rejected++; continue; }

                    var year = ReadInt(record, "year") ?? DateTime.UtcNow.Year;
                    var month = ReadInt(record, "month_number") ?? 1;
                    var category = record.TryGetProperty("service_category", out var cat) ? (cat.GetString() ?? "Unknown") : "Unknown";
                    var count = ReadInt(record, "request_count") ?? 0;
                    if (count <= 0) { rejected++; continue; }

                    var key = (nbhId, year, month, category);
                    aggregates[key] = aggregates.GetValueOrDefault(key, 0) + count;
                    fetched += count;
                }
                catch { rejected++; }
            }
        }

        if (aggregates.Count == 0)
            throw new InvalidOperationException("311 request import returned no usable rows; keeping existing aggregates");

        var importedYears = aggregates.Keys.Select(k => k.Year).Distinct().ToList();
        var existing = await _db.ServiceRequestAggregates
            .Where(sr => importedYears.Contains(sr.Year))
            .ToListAsync(cancellationToken);
        _db.ServiceRequestAggregates.RemoveRange(existing);

        var assessmentCounts = await _db.PropertyAssessmentAggregates
            .ToListAsync(cancellationToken);
        var residentialPropertyCounts = assessmentCounts
            .GroupBy(a => a.NeighbourhoodId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(a => a.AssessmentYear).First().ResidentialPropertyCount);

        foreach (var (key, count) in aggregates)
        {
            if (!neighbourhoods.TryGetValue(key.NeighbourhoodId, out var neighbourhoodId)) continue;

            var entity = ServiceRequestAggregate.Create(
                neighbourhoodId,
                key.Year,
                key.Month,
                key.Category,
                count,
                residentialPropertyCounts.GetValueOrDefault(neighbourhoodId));

            _db.ServiceRequestAggregates.Add(entity);
            inserted++;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, 0, rejected);
    }

    private static int? ReadInt(JsonElement record, string propertyName)
    {
        if (!record.TryGetProperty(propertyName, out var value) || value.ValueKind == JsonValueKind.Null)
            return null;

        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number))
            return number;

        return int.TryParse(value.GetString(), out var parsed) ? parsed : null;
    }
}
