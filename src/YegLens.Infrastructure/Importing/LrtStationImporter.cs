using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class LrtStationImporter : BaseImporter
{
    private readonly YegLensDbContext _db;

    public LrtStationImporter(ISocrataClient socrata, ILogger<LrtStationImporter> logger,
        IMessageBus messageBus, YegLensDbContext db) : base(socrata, logger, messageBus) => _db = db;

    public override string DatasetKey => "lrt_stations";

    protected override bool RequiresUsableRecords => true;

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var neighbourhoods = await _db.Neighbourhoods.Where(n => n.IsResidential).ToListAsync(cancellationToken);
        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);
        foreach (var m in metrics) { m.LrtStationCount = 0; m.NearestLrtStationMetres = null; }

        var fetched = 0; var inserted = 0; var updated = 0; var rejected = 0;

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 5000, cancellationToken))
        {
            var records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();
            fetched += records.Count;
            foreach (var record in records)
            {
                try
                {
                    var lat = GetDouble(record, "latitude");
                    var lng = GetDouble(record, "longitude");
                    if (!lat.HasValue || !lng.HasValue) { rejected++; continue; }

                    var nbhId = FindNearest(neighbourhoods, lat.Value, lng.Value);
                    if (nbhId.HasValue)
                    {
                        var m = metrics.First(x => x.NeighbourhoodId == nbhId.Value);
                        m.LrtStationCount++;
                        var distKm = Dist(lat.Value, lng.Value,
                            neighbourhoods.First(n => n.Id == nbhId.Value).CentroidLat,
                            neighbourhoods.First(n => n.Id == nbhId.Value).CentroidLng);
                        if (m.NearestLrtStationMetres == null || distKm * 1000 < m.NearestLrtStationMetres)
                            m.NearestLrtStationMetres = distKm * 1000;
                        updated++;
                    }
                }
                catch { rejected++; }
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, updated, rejected);
    }

    private static double? GetDouble(JsonElement r, string k) { if (!r.TryGetProperty(k, out var p) || p.ValueKind == JsonValueKind.Null) return null; if (p.ValueKind == JsonValueKind.String && double.TryParse(p.GetString(), out var d)) return d; if (p.ValueKind == JsonValueKind.Number) return p.GetDouble(); return null; }
    private static Guid? FindNearest(List<Neighbourhood> n, double la, double lo) { Neighbourhood? b = null; double bd = double.MaxValue; foreach (var x in n) { var d = Dist(la, lo, x.CentroidLat, x.CentroidLng); if (d < bd) { bd = d; b = x; } } return b?.Id; }
    private static double Dist(double la1, double lo1, double la2, double lo2) { var dLa = (la2 - la1) * Math.PI / 180; var dLo = (lo2 - lo1) * Math.PI / 180; var a = Math.Sin(dLa / 2) * Math.Sin(dLa / 2) + Math.Cos(la1 * Math.PI / 180) * Math.Cos(la2 * Math.PI / 180) * Math.Sin(dLo / 2) * Math.Sin(dLo / 2); return 6371 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a)); }
}
