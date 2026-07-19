using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NetTopologySuite.Features;
using NetTopologySuite.Geometries;
using NetTopologySuite.IO;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class TrailAndParkClosureImporter : BaseImporter
{
    private readonly YegLensDbContext _db;

    public TrailAndParkClosureImporter(ISocrataClient socrata, ILogger<TrailAndParkClosureImporter> logger,
        IMessageBus messageBus, YegLensDbContext db) : base(socrata, logger, messageBus) => _db = db;

    public override string DatasetKey => "trail_closures";

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var neighbourhoods = await _db.Neighbourhoods.Where(n => n.IsResidential).ToListAsync(cancellationToken);
        var existing = await _db.TrailAndParkNotices.ToListAsync(cancellationToken);
        foreach (var n in existing) _db.TrailAndParkNotices.Remove(n);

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
                    var noticeType = GS(record, "notice_type") ?? GS(record, "type") ?? "Closure";
                    var title = GS(record, "title") ?? GS(record, "description") ?? "Trail notice";
                    var description = GS(record, "description");
                    var startUtc = ParseDt(record, "start_date");
                    var endUtc = ParseDt(record, "end_date");
                    var isActive = GS(record, "status")?.Contains("Active", StringComparison.OrdinalIgnoreCase) ?? true;
                    var lat = GD(record, "latitude"); var lng = GD(record, "longitude");
                    Guid? nbhId = null; Geometry? geom = null;

                    if (lat.HasValue && lng.HasValue)
                    {
                        geom = new NetTopologySuite.Geometries.Point(new Coordinate(lng.Value, lat.Value)) { SRID = 4326 };
                        nbhId = Near(neighbourhoods, lat.Value, lng.Value);
                    }
                    else if (record.TryGetProperty("geometry", out var g) && g.ValueKind != JsonValueKind.Null)
                    {
                        var reader = new GeoJsonReader();
                        try { geom = reader.Read<Geometry>(g.GetRawText()); }
                        catch { /* skip invalid geometry */ }
                    }

                    _db.TrailAndParkNotices.Add(TrailAndParkNotice.Create(
                        recordId, noticeType, title, description, startUtc, endUtc, geom, nbhId, isActive));
                    inserted++;
                }
                catch { rejected++; }
            }
        }

        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);
        foreach (var m in metrics) m.ActiveTrailClosureCount = 0;
        foreach (var n in _db.TrailAndParkNotices.Local.Where(n => n.IsActive && n.NeighbourhoodId.HasValue))
        {
            var m = metrics.FirstOrDefault(x => x.NeighbourhoodId == n.NeighbourhoodId);
            if (m != null) m.ActiveTrailClosureCount++;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, updated, rejected);
    }

    private static DateTime? ParseDt(JsonElement r, string k) { var s = GS(r, k); if (s == null) return null; if (DateTime.TryParse(s, out var d)) return d.ToUniversalTime(); return null; }
    private static string? GS(JsonElement r, string k) => r.TryGetProperty(k, out var p) && p.ValueKind != JsonValueKind.Null ? p.GetString() : null;
    private static double? GD(JsonElement r, string k) { if (!r.TryGetProperty(k, out var p) || p.ValueKind == JsonValueKind.Null) return null; if (p.ValueKind == JsonValueKind.String && double.TryParse(p.GetString(), out var d)) return d; if (p.ValueKind == JsonValueKind.Number) return p.GetDouble(); return null; }
    private static Guid? Near(List<Neighbourhood> n, double la, double lo) { Neighbourhood? b = null; double bd = double.MaxValue; foreach (var x in n) { var d = Dist(la, lo, x.CentroidLat, x.CentroidLng); if (d < bd) { bd = d; b = x; } } return b?.Id; }
    private static double Dist(double la1, double lo1, double la2, double lo2) { var dLa = (la2 - la1) * Math.PI / 180; var dLo = (lo2 - lo1) * Math.PI / 180; var a = Math.Sin(dLa / 2) * Math.Sin(dLa / 2) + Math.Cos(la1 * Math.PI / 180) * Math.Cos(la2 * Math.PI / 180) * Math.Sin(dLo / 2) * Math.Sin(dLo / 2); return 6371 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a)); }
}
