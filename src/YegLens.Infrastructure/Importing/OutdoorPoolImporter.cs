using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NetTopologySuite.Geometries;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Domain.Enums;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class OutdoorPoolImporter : BaseImporter
{
    private readonly YegLensDbContext _db;
    private static readonly GeometryFactory Gf = new(new PrecisionModel(), 4326);

    public OutdoorPoolImporter(ISocrataClient socrata, ILogger<OutdoorPoolImporter> logger,
        IMessageBus messageBus, YegLensDbContext db) : base(socrata, logger, messageBus) => _db = db;

    public override string DatasetKey => "outdoor_pools";

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var neighbourhoods = await _db.Neighbourhoods.Where(n => n.IsResidential).ToListAsync(cancellationToken);
        var existingSet = (await _db.Amenities.Where(a => a.SourceKey == DatasetKey).Select(a => a.SourceRecordId).ToListAsync(cancellationToken)).ToHashSet();
        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);
        foreach (var m in metrics) m.OutdoorPoolCount = 0;

        var fetched = 0; var inserted = 0; var updated = 0; var rejected = 0;
        var poolCounts = new Dictionary<Guid, int>();

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 5000, cancellationToken))
        {
            var records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();
            fetched += records.Count;
            foreach (var record in records)
            {
                try
                {
                    var recordId = GetStr(record, ":id") ?? Guid.NewGuid().ToString();
                    if (existingSet.Contains(recordId)) continue;
                    var name = GetStr(record, "pool_name") ?? GetStr(record, "name") ?? "Outdoor Pool";
                    var lat = GetDbl(record, "latitude"); var lng = GetDbl(record, "longitude");
                    Point? loc = lat.HasValue && lng.HasValue ? Gf.CreatePoint(new Coordinate(lng.Value, lat.Value)) : null;
                    var nbhId = lat.HasValue && lng.HasValue ? Nearest(neighbourhoods, lat.Value, lng.Value) : null;
                    var isAccessible = GetStr(record, "accessible") == "Y";

                    _db.Amenities.Add(Amenity.Create(recordId, DatasetKey, AmenityType.OutdoorPool.ToString(),
                        name, loc, nbhId, isAccessible: isAccessible, isSeasonal: true,
                        attributesJson: JsonSerializer.Serialize(record)));
                    inserted++;
                    if (nbhId.HasValue) { poolCounts.TryGetValue(nbhId.Value, out var c); poolCounts[nbhId.Value] = c + 1; }
                }
                catch { rejected++; }
            }
        }

        foreach (var (nbhId, c) in poolCounts) { var m = metrics.FirstOrDefault(x => x.NeighbourhoodId == nbhId); if (m != null) m.OutdoorPoolCount = c; }
        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, updated, rejected);
    }

    private static string? GetStr(JsonElement r, string k) => r.TryGetProperty(k, out var p) && p.ValueKind != JsonValueKind.Null ? p.GetString() : null;
    private static double? GetDbl(JsonElement r, string k) { if (!r.TryGetProperty(k, out var p) || p.ValueKind == JsonValueKind.Null) return null; if (p.ValueKind == JsonValueKind.String && double.TryParse(p.GetString(), out var d)) return d; if (p.ValueKind == JsonValueKind.Number) return p.GetDouble(); return null; }
    private static Guid? Nearest(List<Neighbourhood> n, double la, double lo) { Neighbourhood? b = null; double bd = double.MaxValue; foreach (var x in n) { var d = D(la, lo, x.CentroidLat, x.CentroidLng); if (d < bd) { bd = d; b = x; } } return b?.Id; }
    private static double D(double la1, double lo1, double la2, double lo2) { var dLa = (la2 - la1) * Math.PI / 180; var dLo = (lo2 - lo1) * Math.PI / 180; var a = Math.Sin(dLa / 2) * Math.Sin(dLa / 2) + Math.Cos(la1 * Math.PI / 180) * Math.Cos(la2 * Math.PI / 180) * Math.Sin(dLo / 2) * Math.Sin(dLo / 2); return 6371 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a)); }
}
