using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class ParkImporter : BaseImporter
{
    private readonly YegLensDbContext _db;

    public ParkImporter(ISocrataClient socrata, ILogger<ParkImporter> logger,
        IMessageBus messageBus, YegLensDbContext db)
        : base(socrata, logger, messageBus)
    {
        _db = db;
    }

    public override string DatasetKey => "parks";

    protected override bool RequiresUsableRecords => true;

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var neighbourhoods = await _db.Neighbourhoods.Where(n => n.IsResidential).ToListAsync(cancellationToken);
        var fetched = 0;
        var inserted = 0;
        var rejected = 0;
        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);
        foreach (var m in metrics) m.ParksCount = 0;

        var geoJsonReader = new NetTopologySuite.IO.GeoJsonReader();

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 5000, cancellationToken))
        {
            var records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();
            fetched += records.Count;
            foreach (var record in records)
            {
                try
                {
                    double lat = 0;
                    double lng = 0;
                    if (record.TryGetProperty("geometry_multipolygon", out var geomProp))
                    {
                        var geomJson = geomProp.GetRawText();
                        var geometry = geoJsonReader.Read<NetTopologySuite.Geometries.MultiPolygon>(geomJson);
                        if (geometry != null && geometry.IsValid)
                        {
                            lat = geometry.Centroid.Y;
                            lng = geometry.Centroid.X;
                        }
                    }
                    if (lat == 0 && lng == 0) { rejected++; continue; }
                    inserted++;
                    foreach (var nbh in neighbourhoods)
                    {
                        var dist = DistanceKm(lat, lng, nbh.CentroidLat, nbh.CentroidLng);
                        if (dist < 1)
                        {
                            var m = metrics.FirstOrDefault(x => x.NeighbourhoodId == nbh.Id);
                            if (m != null) m.ParksCount++;
                        }
                    }
                }
                catch { rejected++; }
            }
        }
        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, 0, rejected);
    }

    private static double DistanceKm(double lat1, double lng1, double lat2, double lng2)
    {
        var dLat = (lat2 - lat1) * 111.32;
        var dLng = (lng2 - lng1) * 111.32 * Math.Cos(lat1 * Math.PI / 180);
        return Math.Sqrt(dLat * dLat + dLng * dLng);
    }
}
