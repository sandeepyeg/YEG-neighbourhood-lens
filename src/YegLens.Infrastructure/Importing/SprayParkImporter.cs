using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NetTopologySuite.Geometries;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Domain.Enums;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class SprayParkImporter : BaseImporter
{
    private readonly YegLensDbContext _db;
    private static readonly GeometryFactory GeometryFactory = new(new PrecisionModel(), 4326);

    public SprayParkImporter(ISocrataClient socrata, ILogger<SprayParkImporter> logger,
        IMessageBus messageBus, YegLensDbContext db) : base(socrata, logger, messageBus) => _db = db;

    public override string DatasetKey => "spray_parks";

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var neighbourhoods = await _db.Neighbourhoods.Where(n => n.IsResidential).ToListAsync(cancellationToken);
        var existingSet = (await _db.Amenities.Where(a => a.SourceKey == DatasetKey).Select(a => a.SourceRecordId).ToListAsync(cancellationToken)).ToHashSet();
        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);
        foreach (var m in metrics) m.SprayParkCount = 0;

        var fetched = 0; var inserted = 0; var updated = 0; var rejected = 0;
        var parkCounts = new Dictionary<Guid, int>();

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 5000, cancellationToken))
        {
            var records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();
            fetched += records.Count;
            foreach (var record in records)
            {
                try
                {
                    var recordId = GetString(record, ":id") ?? Guid.NewGuid().ToString();
                    if (existingSet.Contains(recordId)) continue;
                    var name = GetString(record, "park_name") ?? GetString(record, "name") ?? "Spray Park";
                    var lat = GetDouble(record, "latitude");
                    var lng = GetDouble(record, "longitude");
                    Point? location = null;
                    if (lat.HasValue && lng.HasValue) location = GeometryFactory.CreatePoint(new Coordinate(lng.Value, lat.Value));
                    var nbhId = lat.HasValue && lng.HasValue ? FindNearest(neighbourhoods, lat.Value, lng.Value) : null;
                    var isAccessible = GetString(record, "wheelchair_access") == "Y" || GetString(record, "accessible") == "Y";

                    _db.Amenities.Add(Amenity.Create(recordId, DatasetKey, AmenityType.SprayPark.ToString(),
                        name, location, nbhId, isAccessible: isAccessible,
                        attributesJson: JsonSerializer.Serialize(record)));
                    inserted++;
                    if (nbhId.HasValue) { parkCounts.TryGetValue(nbhId.Value, out var c); parkCounts[nbhId.Value] = c + 1; }
                }
                catch { rejected++; }
            }
        }

        foreach (var (nbhId, count) in parkCounts)
        {
            var metric = metrics.FirstOrDefault(m => m.NeighbourhoodId == nbhId);
            if (metric != null) metric.SprayParkCount = count;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, updated, rejected);
    }

    private static string? GetString(JsonElement r, string k) => r.TryGetProperty(k, out var p) && p.ValueKind != JsonValueKind.Null ? p.GetString() : null;
    private static double? GetDouble(JsonElement r, string k) { if (!r.TryGetProperty(k, out var p) || p.ValueKind == JsonValueKind.Null) return null; if (p.ValueKind == JsonValueKind.String && double.TryParse(p.GetString(), out var d)) return d; if (p.ValueKind == JsonValueKind.Number) return p.GetDouble(); return null; }
    private static Guid? FindNearest(List<Neighbourhood> nbh, double lat, double lng) { Neighbourhood? b = null; double bd = double.MaxValue; foreach (var n in nbh) { var d = Dist(lat, lng, n.CentroidLat, n.CentroidLng); if (d < bd) { bd = d; b = n; } } return b?.Id; }
    private static double Dist(double la1, double lo1, double la2, double lo2) { var dLa = (la2 - la1) * Math.PI / 180; var dLo = (lo2 - lo1) * Math.PI / 180; var a = Math.Sin(dLa / 2) * Math.Sin(dLa / 2) + Math.Cos(la1 * Math.PI / 180) * Math.Cos(la2 * Math.PI / 180) * Math.Sin(dLo / 2) * Math.Sin(dLo / 2); return 6371 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a)); }
}
