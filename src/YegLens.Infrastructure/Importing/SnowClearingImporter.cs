using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NetTopologySuite.Geometries;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class SnowClearingImporter : BaseImporter
{
    private readonly YegLensDbContext _db;

    public SnowClearingImporter(ISocrataClient socrata, ILogger<SnowClearingImporter> logger,
        IMessageBus messageBus, YegLensDbContext db) : base(socrata, logger, messageBus) => _db = db;

    public override string DatasetKey => "snow_clearing";

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var existing = await _db.SnowClearingRoutes.ToListAsync(cancellationToken);
        foreach (var s in existing) _db.SnowClearingRoutes.Remove(s);

        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);
        foreach (var m in metrics) m.ActiveSnowRouteCount = 0;

        // Circuit breaker: fail fast if 3 consecutive errors
        var errorCount = 0;

        var fetched = 0; var inserted = 0; var updated = 0; var rejected = 0;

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
                    var status = feature.Attributes.Exists("status")
                        ? feature.Attributes["status"]?.ToString() ?? "unknown"
                        : "unknown";
                    var routeType = feature.Attributes.Exists("route_type")
                        ? feature.Attributes["route_type"]?.ToString() ?? "unknown"
                        : "unknown";

                    var statusUpdatedUtc = DateTime.UtcNow; // No explicit timestamp field known

                    _db.SnowClearingRoutes.Add(SnowClearingRoute.Create(
                        recordId, status, routeType, feature.Geometry, statusUpdatedUtc));
                    inserted++;
                    fetched++;
                }
                catch { rejected++; if (++errorCount >= 3) break; }
            }
        }
        catch (Exception ex)
        {
            if (++errorCount >= 3)
            {
                Logger.LogWarning("Snow clearing circuit breaker triggered: {Error}", ex.Message);
                return (fetched, inserted, updated, rejected);
            }
        }

        // Count active routes per neighbourhood (approximate by bounding box overlap)
        var neighbourhoods = await _db.Neighbourhoods.Where(n => n.IsResidential && n.Geometry != null).ToListAsync(cancellationToken);
        foreach (var nbh in neighbourhoods)
        {
            var m = metrics.FirstOrDefault(x => x.NeighbourhoodId == nbh.Id);
            if (m == null) continue;
            var count = 0;
            foreach (var route in _db.SnowClearingRoutes.Local.Where(r => r.Geometry != null))
            {
                try
                {
                    if (route.Geometry!.EnvelopeInternal.Intersects(nbh.Geometry!.EnvelopeInternal))
                        count++;
                }
                catch { /* skip */ }
            }
            m.ActiveSnowRouteCount = count;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, updated, rejected);
    }
}
