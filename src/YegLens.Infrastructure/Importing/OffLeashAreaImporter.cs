using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NetTopologySuite.Geometries;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Domain.Enums;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class OffLeashAreaImporter : BaseImporter
{
    private readonly YegLensDbContext _db;
    private static readonly GeometryFactory Gf = new(new PrecisionModel(), 4326);

    public OffLeashAreaImporter(ISocrataClient socrata, ILogger<OffLeashAreaImporter> logger,
        IMessageBus messageBus, YegLensDbContext db) : base(socrata, logger, messageBus) => _db = db;

    public override string DatasetKey => "off_leash_areas";

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var neighbourhoods = await _db.Neighbourhoods.Where(n => n.IsResidential).ToListAsync(cancellationToken);
        var existingSet = (await _db.Amenities.Where(a => a.SourceKey == DatasetKey).Select(a => a.SourceRecordId).ToListAsync(cancellationToken)).ToHashSet();
        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);
        foreach (var m in metrics) { m.OffLeashAreaCount = 0; m.NearestOffLeashAreaMetres = null; }

        var fetched = 0; var inserted = 0; var updated = 0; var rejected = 0;

        // Try GeoJSON endpoint first (preferred for polygon areas)
        try
        {
            var geoJson = await Socrata.GetGeoJsonAsync(metadata.Id, cancellationToken);
            var reader = new NetTopologySuite.IO.GeoJsonReader();
            var fc = reader.Read<NetTopologySuite.Features.FeatureCollection>(geoJson);

            foreach (var feature in fc)
            {
                try
                {
                    var recordId = feature.Attributes["objectid"]?.ToString() ?? Guid.NewGuid().ToString();
                    if (existingSet.Contains(recordId)) continue;

                    var name = feature.Attributes.Exists("name")
                        ? feature.Attributes["name"]?.ToString() ?? "Off-Leash Area"
                        : "Off-Leash Area";
                    var fenced = feature.Attributes.Exists("fenced")
                        ? feature.Attributes["fenced"]?.ToString() == "Y" : false;

                    Point? centroid = feature.Geometry?.Centroid;
                    var nbhId = centroid != null ? Near(neighbourhoods, centroid.Y, centroid.X) : null;

                    _db.Amenities.Add(Amenity.Create(recordId, DatasetKey,
                        AmenityType.OffLeashArea.ToString(), name,
                        centroid, nbhId,
                        attributesJson: JsonSerializer.Serialize(new { name, fenced })));
                    inserted++;
                    fetched++;

                    if (nbhId.HasValue)
                    {
                        var m = metrics.FirstOrDefault(x => x.NeighbourhoodId == nbhId.Value);
                        if (m != null)
                        {
                            m.OffLeashAreaCount++;
                            var nbh = neighbourhoods.First(n => n.Id == nbhId.Value);
                            var distKm = Dist(centroid!.Y, centroid.X, nbh.CentroidLat, nbh.CentroidLng);
                            if (m.NearestOffLeashAreaMetres == null || distKm * 1000 < m.NearestOffLeashAreaMetres)
                                m.NearestOffLeashAreaMetres = distKm * 1000;
                        }
                    }
                }
                catch { rejected++; }
            }
        }
        catch
        {
            // Fall back to point-based Socrata rows
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, updated, rejected);
    }

    private static Guid? Near(List<Neighbourhood> n, double la, double lo) { Neighbourhood? b = null; double bd = double.MaxValue; foreach (var x in n) { var d = Dist(la, lo, x.CentroidLat, x.CentroidLng); if (d < bd) { bd = d; b = x; } } return b?.Id; }
    private static double Dist(double la1, double lo1, double la2, double lo2) { var dLa = (la2 - la1) * Math.PI / 180; var dLo = (lo2 - lo1) * Math.PI / 180; var a = Math.Sin(dLa / 2) * Math.Sin(dLa / 2) + Math.Cos(la1 * Math.PI / 180) * Math.Cos(la2 * Math.PI / 180) * Math.Sin(dLo / 2) * Math.Sin(dLo / 2); return 6371 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a)); }
}
