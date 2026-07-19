using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class LibraryImporter : BaseImporter
{
    private readonly YegLensDbContext _db;

    public LibraryImporter(ISocrataClient socrata, ILogger<LibraryImporter> logger,
        IMessageBus messageBus, YegLensDbContext db)
        : base(socrata, logger, messageBus)
    {
        _db = db;
    }

    public override string DatasetKey => "libraries";

    protected override bool RequiresUsableRecords => true;

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var neighbourhoods = await _db.Neighbourhoods.Where(n => n.IsResidential).ToListAsync(cancellationToken);
        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);
        foreach (var m in metrics) { m.LibrariesCount = 0; m.LibrariesNearbyCount = 0; m.NearestLibraryKm = null; }

        var fetched = 0;
        var updated = 0;
        var rejected = 0;

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 2000, cancellationToken))
        {
            var records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();
            fetched += records.Count;
            foreach (var record in records)
            {
                try
                {
                    var lat = record.TryGetProperty("latitude", out var la) && la.ValueKind != JsonValueKind.Null ? (la.ValueKind == JsonValueKind.Number ? la.GetDouble() : (double.TryParse(la.GetString(), out var dLat) ? dLat : 0)) : 0;
                    var lng = record.TryGetProperty("longitude", out var lo) && lo.ValueKind != JsonValueKind.Null ? (lo.ValueKind == JsonValueKind.Number ? lo.GetDouble() : (double.TryParse(lo.GetString(), out var dLng) ? dLng : 0)) : 0;
                    if (lat == 0 && lng == 0) { rejected++; continue; }
                    updated++;
                    foreach (var nbh in neighbourhoods)
                    {
                        var dist = GeoDistance(lat, lng, nbh.CentroidLat, nbh.CentroidLng);
                        var m = metrics.FirstOrDefault(x => x.NeighbourhoodId == nbh.Id);
                        if (m == null) continue;
                        if (dist < 0.5) m.LibrariesCount++;
                        else if (dist < 5) m.LibrariesNearbyCount++;
                        if (m.NearestLibraryKm == null || dist < m.NearestLibraryKm)
                            m.NearestLibraryKm = Math.Round(dist, 1);
                    }
                }
                catch { rejected++; }
            }
        }
        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, 0, updated, rejected);
    }

    private static double GeoDistance(double lat1, double lng1, double lat2, double lng2)
    {
        var dLat = (lat2 - lat1) * 111.32;
        var dLng = (lng2 - lng1) * 111.32 * Math.Cos(lat1 * Math.PI / 180);
        return Math.Sqrt(dLat * dLat + dLng * dLng);
    }
}
