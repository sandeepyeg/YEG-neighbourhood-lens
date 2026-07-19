using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NetTopologySuite.Geometries;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Domain.Enums;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class GreenShackImporter : BaseImporter
{
    private readonly YegLensDbContext _db;
    private static readonly GeometryFactory Gf = new(new PrecisionModel(), 4326);

    public GreenShackImporter(ISocrataClient socrata, ILogger<GreenShackImporter> logger,
        IMessageBus messageBus, YegLensDbContext db) : base(socrata, logger, messageBus) => _db = db;

    public override string DatasetKey => "green_shack";

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var neighbourhoods = await _db.Neighbourhoods.Where(n => n.IsResidential).ToListAsync(cancellationToken);
        var existingAmenities = await _db.Amenities.Where(a => a.SourceKey == DatasetKey).ToListAsync(cancellationToken);
        foreach (var a in existingAmenities) _db.Amenities.Remove(a);

        var fetched = 0; var inserted = 0; var updated = 0; var rejected = 0;

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 5000, cancellationToken))
        {
            var records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();
            fetched += records.Count;
            foreach (var record in records)
            {
                try
                {
                    var recordId = GS(record, ":id") ?? Guid.NewGuid().ToString();
                    var name = GS(record, "site_name") ?? GS(record, "name") ?? "Green Shack";
                    var lat = GD(record, "latitude"); var lng = GD(record, "longitude");
                    Point? loc = lat.HasValue && lng.HasValue ? Gf.CreatePoint(new Coordinate(lng.Value, lat.Value)) : null;
                    var nbhId = lat.HasValue && lng.HasValue ? Near(neighbourhoods, lat.Value, lng.Value) : null;

                    _db.Amenities.Add(Amenity.Create(recordId, DatasetKey, AmenityType.GreenShack.ToString(),
                        name, loc, nbhId, isSeasonal: true,
                        attributesJson: JsonSerializer.Serialize(record)));
                    inserted++;
                }
                catch { rejected++; }
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, updated, rejected);
    }

    private static string? GS(JsonElement r, string k) => r.TryGetProperty(k, out var p) && p.ValueKind != JsonValueKind.Null ? p.GetString() : null;
    private static double? GD(JsonElement r, string k) { if (!r.TryGetProperty(k, out var p) || p.ValueKind == JsonValueKind.Null) return null; if (p.ValueKind == JsonValueKind.String && double.TryParse(p.GetString(), out var d)) return d; if (p.ValueKind == JsonValueKind.Number) return p.GetDouble(); return null; }
    private static Guid? Near(List<Neighbourhood> n, double la, double lo) { Neighbourhood? b = null; double bd = double.MaxValue; foreach (var x in n) { var d = Dist(la, lo, x.CentroidLat, x.CentroidLng); if (d < bd) { bd = d; b = x; } } return b?.Id; }
    private static double Dist(double la1, double lo1, double la2, double lo2) { var dLa = (la2 - la1) * Math.PI / 180; var dLo = (lo2 - lo1) * Math.PI / 180; var a = Math.Sin(dLa / 2) * Math.Sin(dLa / 2) + Math.Cos(la1 * Math.PI / 180) * Math.Cos(la2 * Math.PI / 180) * Math.Sin(dLo / 2) * Math.Sin(dLo / 2); return 6371 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a)); }
}
