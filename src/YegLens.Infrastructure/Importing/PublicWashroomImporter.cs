using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NetTopologySuite.Geometries;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Domain.Enums;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class PublicWashroomImporter : BaseImporter
{
    private readonly YegLensDbContext _db;
    private static readonly GeometryFactory Gf = new(new PrecisionModel(), 4326);

    public PublicWashroomImporter(ISocrataClient socrata, ILogger<PublicWashroomImporter> logger,
        IMessageBus messageBus, YegLensDbContext db) : base(socrata, logger, messageBus) => _db = db;

    public override string DatasetKey => "public_washrooms";

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var neighbourhoods = await _db.Neighbourhoods.Where(n => n.IsResidential).ToListAsync(cancellationToken);
        var existingSet = (await _db.Amenities.Where(a => a.SourceKey == DatasetKey).Select(a => a.SourceRecordId).ToListAsync(cancellationToken)).ToHashSet();
        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);
        foreach (var m in metrics) { m.PublicWashroomCount = 0; m.AccessibleAmenityCount = 0; }

        var fetched = 0; var inserted = 0; var updated = 0; var rejected = 0;
        var counters = new Dictionary<Guid, (int total, int accessible)>();

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 5000, cancellationToken))
        {
            var records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();
            fetched += records.Count;
            foreach (var record in records)
            {
                try
                {
                    var recordId = GS(record, ":id") ?? Guid.NewGuid().ToString();
                    if (existingSet.Contains(recordId)) continue;
                    var name = GS(record, "name") ?? GS(record, "location") ?? "Public Washroom";
                    var lat = GD(record, "latitude"); var lng = GD(record, "longitude");
                    var hours = GS(record, "hours") ?? GS(record, "operating_hours");
                    var isSeasonal = (GS(record, "type") ?? "").Contains("Seasonal", StringComparison.OrdinalIgnoreCase);
                    var isAccessible = GS(record, "accessible") == "Y" || GS(record, "wheelchair_accessible") == "Y";

                    Point? loc = lat.HasValue && lng.HasValue ? Gf.CreatePoint(new Coordinate(lng.Value, lat.Value)) : null;
                    var nbhId = lat.HasValue && lng.HasValue ? Near(neighbourhoods, lat.Value, lng.Value) : null;

                    _db.Amenities.Add(Amenity.Create(recordId, DatasetKey, AmenityType.PublicWashroom.ToString(),
                        name, loc, nbhId, isAccessible: isAccessible, isSeasonal: isSeasonal,
                        operatingHoursJson: hours,
                        attributesJson: JsonSerializer.Serialize(record)));
                    inserted++;
                    if (nbhId.HasValue)
                    {
                        counters.TryGetValue(nbhId.Value, out var c);
                        counters[nbhId.Value] = (c.total + 1, c.accessible + (isAccessible ? 1 : 0));
                    }
                }
                catch { rejected++; }
            }
        }

        foreach (var (nbhId, (total, accessible)) in counters)
        {
            var m = metrics.FirstOrDefault(x => x.NeighbourhoodId == nbhId);
            if (m == null) continue;
            m.PublicWashroomCount += total;
            m.AccessibleAmenityCount += accessible;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, updated, rejected);
    }

    private static string? GS(JsonElement r, string k) => r.TryGetProperty(k, out var p) && p.ValueKind != JsonValueKind.Null ? p.GetString() : null;
    private static double? GD(JsonElement r, string k) { if (!r.TryGetProperty(k, out var p) || p.ValueKind == JsonValueKind.Null) return null; if (p.ValueKind == JsonValueKind.String && double.TryParse(p.GetString(), out var d)) return d; if (p.ValueKind == JsonValueKind.Number) return p.GetDouble(); return null; }
    private static Guid? Near(List<Neighbourhood> n, double la, double lo) { Neighbourhood? b = null; double bd = double.MaxValue; foreach (var x in n) { var d = Dist(la, lo, x.CentroidLat, x.CentroidLng); if (d < bd) { bd = d; b = x; } } return b?.Id; }
    private static double Dist(double la1, double lo1, double la2, double lo2) { var dLa = (la2 - la1) * Math.PI / 180; var dLo = (lo2 - lo1) * Math.PI / 180; var a = Math.Sin(dLa / 2) * Math.Sin(dLa / 2) + Math.Cos(la1 * Math.PI / 180) * Math.Cos(la2 * Math.PI / 180) * Math.Sin(dLo / 2) * Math.Sin(dLo / 2); return 6371 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a)); }
}
