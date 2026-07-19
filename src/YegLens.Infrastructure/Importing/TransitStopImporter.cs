using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class TransitStopImporter : BaseImporter
{
    private readonly YegLensDbContext _db;

    public TransitStopImporter(ISocrataClient socrata, ILogger<TransitStopImporter> logger,
        IMessageBus messageBus, YegLensDbContext db)
        : base(socrata, logger, messageBus)
    {
        _db = db;
    }

    public override string DatasetKey => "transit_stops";

    protected override bool RequiresUsableRecords => true;

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var neighbourhoods = await _db.Neighbourhoods.Where(n => n.IsResidential).ToListAsync(cancellationToken);
        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);
        foreach (var m in metrics) { m.TransitStopsCount = 0; m.TransitStopsPerSqKm = 0; }

        var fetched = 0;
        var updated = 0;
        var rejected = 0;
        var counts = new Dictionary<Guid, int>();

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 5000, cancellationToken))
        {
            var records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();
            fetched += records.Count;
            foreach (var record in records)
            {
                try
                {
                    var lat = record.TryGetProperty("stop_lat", out var la) && la.ValueKind != JsonValueKind.Null ? (la.ValueKind == JsonValueKind.Number ? la.GetDouble() : (double.TryParse(la.GetString(), out var parsedLat) ? parsedLat : 0)) : 0;
                    var lng = record.TryGetProperty("stop_lon", out var lo) && lo.ValueKind != JsonValueKind.Null ? (lo.ValueKind == JsonValueKind.Number ? lo.GetDouble() : (double.TryParse(lo.GetString(), out var parsedLng) ? parsedLng : 0)) : 0;
                    if (lat == 0 && lng == 0) { rejected++; continue; }
                    updated++;
                    foreach (var nbh in neighbourhoods)
                    {
                        var dLat = (lat - nbh.CentroidLat) * 111.32;
                        var dLng = (lng - nbh.CentroidLng) * 111.32 * Math.Cos(nbh.CentroidLat * Math.PI / 180);
                        if (Math.Sqrt(dLat * dLat + dLng * dLng) < 1)
                        {
                            if (!counts.ContainsKey(nbh.Id)) counts[nbh.Id] = 0;
                            counts[nbh.Id]++;
                        }
                    }
                }
                catch { rejected++; }
            }
        }
        foreach (var m in metrics)
        {
            var count = counts.GetValueOrDefault(m.NeighbourhoodId, 0);
            m.TransitStopsCount = count;
            var nbh = neighbourhoods.FirstOrDefault(n => n.Id == m.NeighbourhoodId);
            if (nbh != null && nbh.AreaSqKm > 0)
                m.TransitStopsPerSqKm = Math.Round(count / nbh.AreaSqKm, 1);
        }
        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, 0, updated, rejected);
    }
}
