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

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var fetched = 0;
        var rejected = 0;
        var inserted = 0;

        // Aggregate: neighbourhood_id → year → month → category → count
        var aggregates = new Dictionary<string, Dictionary<string, int>>();

        var neighbourhoods = await _db.Neighbourhoods
            .Where(n => n.IsResidential)
            .ToDictionaryAsync(n => n.CityNeighbourhoodId, n => n.Id, cancellationToken);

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
                    var nbhId = record.TryGetProperty("neighbourhood_id", out var nid) ? nid.GetString() : null;
                    if (nbhId == null || !neighbourhoods.ContainsKey(nbhId)) { rejected++; continue; }

                    var year = record.TryGetProperty("year", out var y) ? y.GetInt32() : DateTime.UtcNow.Year;
                    var month = record.TryGetProperty("month_number", out var m) ? m.GetInt32() : 1;
                    var category = record.TryGetProperty("service_category", out var cat) ? (cat.GetString() ?? "Unknown") : "Unknown";

                    var key = $"{nbhId}|{year}|{month}|{category}";
                    if (!aggregates.ContainsKey(key)) aggregates[key] = new();
                    aggregates[key][category] = aggregates[key].GetValueOrDefault(category, 0) + 1;
                }
                catch { rejected++; }
            }
        }

        foreach (var (key, _) in aggregates)
        {
            var parts = key.Split('|');
            var nbhId = parts[0];
            var year = int.Parse(parts[1]);
            var month = int.Parse(parts[2]);
            var category = parts[3];

            if (!neighbourhoods.ContainsKey(nbhId)) continue;

            var entity = ServiceRequestAggregate.Create(
                neighbourhoods[nbhId], year, month, category, 1, 100);

            _db.ServiceRequestAggregates.Add(entity);
            inserted++;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, 0, rejected);
    }
}
