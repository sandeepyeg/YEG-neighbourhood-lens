using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NetTopologySuite.Geometries;
using NetTopologySuite.IO;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class NaturalizedAreaImporter : BaseImporter
{
    private readonly YegLensDbContext _db;

    public NaturalizedAreaImporter(ISocrataClient socrata, ILogger<NaturalizedAreaImporter> logger,
        IMessageBus messageBus, YegLensDbContext db) : base(socrata, logger, messageBus) => _db = db;

    public override string DatasetKey => "naturalized_areas";

    protected override bool RequiresUsableRecords => true;

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var neighbourhoods = await _db.Neighbourhoods.Where(n => n.IsResidential && n.Geometry != null).ToListAsync(cancellationToken);

        var existing = await _db.NaturalizedAreas.ToListAsync(cancellationToken);
        foreach (var a in existing) _db.NaturalizedAreas.Remove(a);

        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);
        foreach (var m in metrics) m.NaturalizedAreaPercentage = 0;

        var fetched = 0; var inserted = 0; var updated = 0; var rejected = 0;

        var geoJson = await Socrata.GetGeoJsonAsync(metadata.Id, cancellationToken);
        var reader = new GeoJsonReader();
        var areaByNeighbourhood = new Dictionary<Guid, double>();

        try
        {
            var fc = reader.Read<NetTopologySuite.Features.FeatureCollection>(geoJson);
            foreach (var feature in fc)
            {
                try
                {
                    if (feature.Geometry is not MultiPolygon && feature.Geometry is not Polygon)
                    { rejected++; continue; }

                    var geom = feature.Geometry as MultiPolygon
                        ?? new MultiPolygon(new[] { (Polygon)feature.Geometry });

                    var recordId = AttributeValue(feature.Attributes, "objectid")
                        ?? AttributeValue(feature.Attributes, "id")
                        ?? Guid.NewGuid().ToString();
                    var sourceAreaSquareMetres = AttributeDouble(feature.Attributes, "area");
                    if (sourceAreaSquareMetres <= 0)
                    {
                        rejected++;
                        continue;
                    }

                    _db.NaturalizedAreas.Add(NaturalizedArea.Create(
                        recordId, geom, null, sourceAreaSquareMetres,
                        attributesJson: JsonSerializer.Serialize(ToDictionary(feature.Attributes))));
                    inserted++;
                    fetched++;

                    foreach (var nbh in neighbourhoods)
                    {
                        try
                        {
                            var intersection = nbh.Geometry!.Intersection(geom);
                            if (intersection != null && !intersection.IsEmpty)
                            {
                                var intersectionRatio = geom.Area > 0
                                    ? Math.Clamp(intersection.Area / geom.Area, 0, 1)
                                    : 1;
                                areaByNeighbourhood.TryGetValue(nbh.Id, out var a);
                                areaByNeighbourhood[nbh.Id] = a + sourceAreaSquareMetres * intersectionRatio;
                            }
                        }
                        catch { /* skip */ }
                    }
                }
                catch { rejected++; }
            }
        }
        catch { /* parse error */ }

        foreach (var (nbhId, area) in areaByNeighbourhood)
        {
            var nbh = neighbourhoods.FirstOrDefault(n => n.Id == nbhId);
            var m = metrics.FirstOrDefault(x => x.NeighbourhoodId == nbhId);
            if (nbh == null || m == null || nbh.AreaSqKm <= 0) continue;
            m.NaturalizedAreaPercentage = (area / (nbh.AreaSqKm * 1_000_000)) * 100;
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

    private static double AttributeDouble(NetTopologySuite.Features.IAttributesTable attributes, string name)
    {
        var value = AttributeValue(attributes, name);
        return double.TryParse(value, out var parsed) ? parsed : 0;
    }
}
