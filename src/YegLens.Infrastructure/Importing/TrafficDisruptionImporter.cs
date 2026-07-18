using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class TrafficDisruptionImporter : BaseImporter
{
    private readonly YegLensDbContext _db;

    public TrafficDisruptionImporter(
        ISocrataClient socrata,
        ILogger<TrafficDisruptionImporter> logger,
        IMessageBus messageBus,
        YegLensDbContext db)
        : base(socrata, logger, messageBus)
    {
        _db = db;
    }

    public override string DatasetKey => "traffic_disruptions";

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var fetched = 0;
        var rejected = 0;

        // Reset active disruption counts
        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);
        foreach (var m in metrics) m.ActiveDisruptionCount = 0;

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 5000, cancellationToken))
        {
            var records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();
            fetched += records.Count;

            foreach (var record in records)
            {
                try
                {
                    var status = record.TryGetProperty("status", out var s) ? s.GetString() : null;
                    if (status != "Active") continue;

                    var point = record.TryGetProperty("point", out var p) ? p : default;
                    if (point.ValueKind == JsonValueKind.Null) { rejected++; continue; }

                    var lat = point.GetProperty("coordinates")[1].GetDouble();
                    var lng = point.GetProperty("coordinates")[0].GetDouble();

                    var nearby = await _db.Neighbourhoods
                        .Where(n => n.IsResidential)
                        .ToListAsync(cancellationToken);

                    // Simple distance-based check for nearby disruptions
                    foreach (var nbh in nearby)
                    {
                        var distKm = Math.Sqrt(
                            Math.Pow((lat - nbh.CentroidLat) * 111.32, 2) +
                            Math.Pow((lng - nbh.CentroidLng) * 111.32 * Math.Cos(nbh.CentroidLat * Math.PI / 180), 2));

                        if (distKm < 3)
                        {
                            var metric = metrics.FirstOrDefault(m => m.NeighbourhoodId == nbh.Id);
                            if (metric != null) metric.ActiveDisruptionCount++;
                        }
                    }
                }
                catch { rejected++; }
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, 0, metrics.Count, rejected);
    }
}
