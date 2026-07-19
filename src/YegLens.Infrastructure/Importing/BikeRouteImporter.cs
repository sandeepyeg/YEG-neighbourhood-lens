using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NetTopologySuite.Geometries;
using NetTopologySuite.IO;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class BikeRouteImporter : BaseImporter
{
    private readonly YegLensDbContext _db;

    public BikeRouteImporter(ISocrataClient socrata, ILogger<BikeRouteImporter> logger,
        IMessageBus messageBus, YegLensDbContext db) : base(socrata, logger, messageBus) => _db = db;

    public override string DatasetKey => "bike_routes";

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var neighbourhoods = await _db.Neighbourhoods.Where(n => n.IsResidential && n.Geometry != null).ToListAsync(cancellationToken);

        var existingRoutes = await _db.BikeRouteSegments.ToListAsync(cancellationToken);
        foreach (var r in existingRoutes) _db.BikeRouteSegments.Remove(r);

        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);
        foreach (var m in metrics) { m.BikeRouteLengthKm = 0; m.NearestBikeRouteMetres = null; }

        var fetched = 0; var inserted = 0; var updated = 0; var rejected = 0;

        // Fetch GeoJSON for bike routes
        var geoJson = await Socrata.GetGeoJsonAsync(metadata.Id, cancellationToken);
        var reader = new GeoJsonReader();

        try
        {
            var featureCollection = reader.Read<NetTopologySuite.Features.FeatureCollection>(geoJson);
            foreach (var feature in featureCollection)
            {
                try
                {
                    if (feature.Geometry is not MultiLineString && feature.Geometry is not LineString)
                    {
                        rejected++;
                        continue;
                    }

                    var geom = feature.Geometry as MultiLineString
                        ?? new MultiLineString(new[] { (LineString)feature.Geometry });

                    var recordId = feature.Attributes["objectid"]?.ToString()
                        ?? feature.Attributes["route_id"]?.ToString()
                        ?? Guid.NewGuid().ToString();

                    var routeType = feature.Attributes.Exists("route_type")
                        ? feature.Attributes["route_type"]?.ToString() ?? "unknown"
                        : "unknown";
                    var status = feature.Attributes.Exists("status")
                        ? feature.Attributes["status"]?.ToString() ?? "existing"
                        : "existing";

                    var segment = BikeRouteSegment.Create(
                        recordId, routeType, status, geom, geom.Length,
                        attributesJson: JsonSerializer.Serialize(feature.Attributes));
                    _db.BikeRouteSegments.Add(segment);
                    inserted++;
                    fetched++;

                    // Calculate intersection with each neighbourhood
                    foreach (var nbh in neighbourhoods)
                    {
                        if (nbh.Geometry == null) continue;
                        try
                        {
                            var intersection = nbh.Geometry.Intersection(geom);
                            if (intersection != null && !intersection.IsEmpty)
                            {
                                var lengthKm = intersection.Length / 1000;
                                var m = metrics.First(x => x.NeighbourhoodId == nbh.Id);
                                m.BikeRouteLengthKm += lengthKm;

                                // Approximate nearest distance from neighbourhood centroid
                                var centroid = nbh.Geometry.Centroid;
                                var distM = centroid.Distance(geom) * (Math.PI / 180) * 6371000; // rough WGS84 conversion
                                if (m.NearestBikeRouteMetres == null || distM < m.NearestBikeRouteMetres)
                                    m.NearestBikeRouteMetres = distM;
                            }
                        }
                        catch { /* skip invalid intersections */ }
                    }
                }
                catch { rejected++; }
            }
        }
        catch { /* GeoJSON parse failure */ }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, updated, rejected);
    }
}
