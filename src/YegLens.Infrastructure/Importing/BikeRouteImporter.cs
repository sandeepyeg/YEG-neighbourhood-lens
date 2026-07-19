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

    protected override bool RequiresUsableRecords => true;

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var neighbourhoods = await _db.Neighbourhoods.Where(n => n.IsResidential && n.Geometry != null).ToListAsync(cancellationToken);

        var existingRoutes = await _db.BikeRouteSegments.ToListAsync(cancellationToken);
        foreach (var r in existingRoutes) _db.BikeRouteSegments.Remove(r);

        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);
        foreach (var m in metrics) { m.BikeRouteLengthKm = 0; m.NearestBikeRouteMetres = null; }

        var fetched = 0; var inserted = 0; var updated = 0; var rejected = 0;
        Exception? firstRejectedException = null;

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

                    var recordId = AttributeValue(feature.Attributes, "objectid")
                        ?? AttributeValue(feature.Attributes, "id")
                        ?? AttributeValue(feature.Attributes, "route_id")
                        ?? Guid.NewGuid().ToString();

                    var routeType = AttributeValue(feature.Attributes, "route_type")
                        ?? AttributeValue(feature.Attributes, "type")
                        ?? AttributeValue(feature.Attributes, "classification")
                        ?? "unknown";
                    var status = AttributeValue(feature.Attributes, "status") ?? "existing";

                    var segment = BikeRouteSegment.Create(
                        recordId, routeType, status, geom, CalculateLengthKm(geom) * 1000,
                        attributesJson: JsonSerializer.Serialize(ToDictionary(feature.Attributes)));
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
                                var lengthKm = CalculateLengthKm(intersection);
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
                catch (Exception ex)
                {
                    firstRejectedException ??= ex;
                    rejected++;
                }
            }
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Failed to parse Bike Routes GeoJSON response");
        }

        if (firstRejectedException != null)
        {
            Logger.LogWarning(firstRejectedException, "First rejected bike route feature");
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, updated, rejected);
    }

    private static Dictionary<string, object?> ToDictionary(NetTopologySuite.Features.IAttributesTable attributes)
    {
        var values = new Dictionary<string, object?>();
        foreach (var name in attributes.GetNames())
        {
            values[name] = attributes[name];
        }

        return values;
    }

    private static string? AttributeValue(NetTopologySuite.Features.IAttributesTable attributes, string name) =>
        attributes.Exists(name) ? attributes[name]?.ToString() : null;

    private static double CalculateLengthKm(Geometry geometry)
    {
        var length = 0d;
        for (var i = 0; i < geometry.NumGeometries; i++)
        {
            length += geometry.GetGeometryN(i) switch
            {
                LineString line => CalculateLineLengthKm(line),
                MultiLineString multiLine => CalculateLengthKm(multiLine),
                GeometryCollection collection => CalculateLengthKm(collection),
                _ => 0
            };
        }

        return length;
    }

    private static double CalculateLineLengthKm(LineString line)
    {
        var coordinates = line.Coordinates;
        var length = 0d;
        for (var i = 1; i < coordinates.Length; i++)
        {
            length += HaversineKm(coordinates[i - 1], coordinates[i]);
        }

        return length;
    }

    private static double HaversineKm(Coordinate a, Coordinate b)
    {
        const double earthRadiusKm = 6371;
        var lat1 = DegreesToRadians(a.Y);
        var lat2 = DegreesToRadians(b.Y);
        var deltaLat = DegreesToRadians(b.Y - a.Y);
        var deltaLon = DegreesToRadians(b.X - a.X);
        var h = Math.Sin(deltaLat / 2) * Math.Sin(deltaLat / 2) +
            Math.Cos(lat1) * Math.Cos(lat2) * Math.Sin(deltaLon / 2) * Math.Sin(deltaLon / 2);
        return earthRadiusKm * 2 * Math.Atan2(Math.Sqrt(h), Math.Sqrt(1 - h));
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180;
}
