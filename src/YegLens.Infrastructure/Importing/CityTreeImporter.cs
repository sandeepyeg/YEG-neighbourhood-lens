using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NetTopologySuite.Geometries;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class CityTreeImporter : BaseImporter
{
    private readonly YegLensDbContext _db;
    private static readonly GeometryFactory Gf = new(new PrecisionModel(), 4326);

    public CityTreeImporter(ISocrataClient socrata, ILogger<CityTreeImporter> logger,
        IMessageBus messageBus, YegLensDbContext db) : base(socrata, logger, messageBus) => _db = db;

    public override string DatasetKey => "city_trees";

    protected override bool RequiresUsableRecords => true;

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var neighbourhoods = await _db.Neighbourhoods.Where(n => n.IsResidential).ToListAsync(cancellationToken);
        var neighbourhoodsByName = neighbourhoods
            .GroupBy(n => Normalize(n.Name))
            .ToDictionary(g => g.Key, g => g.First());

        await _db.CityTrees.ExecuteDeleteAsync(cancellationToken);

        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);
        foreach (var m in metrics) { m.TreeCount = 0; m.TreesPerSquareKm = 0; }

        var fetched = 0; var inserted = 0; var updated = 0; var rejected = 0;
        var treeCounts = new Dictionary<Guid, int>();

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 5000, cancellationToken))
        {
            var records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();
            fetched += records.Count;
            foreach (var record in records)
            {
                try
                {
                    var recordId = GS(record, "id") ?? GS(record, ":id") ?? Guid.NewGuid().ToString();
                    var count = GI(record, "count") ?? 1;
                    var neighbourhoodName = GS(record, "neighbourhood_name");
                    var lat = GD(record, "latitude"); var lng = GD(record, "longitude");
                    var species = GS(record, "species_botanical") ?? GS(record, "genus");
                    var commonName = GS(record, "species") ?? GS(record, "common_name");
                    var condition = GS(record, "condition_percent") ?? GS(record, "condition");
                    var diameter = GD(record, "diameter_breast_height") ?? GD(record, "diameter");

                    Point? loc = null; Guid? nbhId = null;
                    if (!string.IsNullOrWhiteSpace(neighbourhoodName) &&
                        neighbourhoodsByName.TryGetValue(Normalize(neighbourhoodName), out var namedNeighbourhood))
                    {
                        nbhId = namedNeighbourhood.Id;
                    }

                    if (lat.HasValue && lng.HasValue)
                    {
                        loc = Gf.CreatePoint(new Coordinate(lng.Value, lat.Value));
                        nbhId ??= Near(neighbourhoods, lat.Value, lng.Value);
                    }

                    _db.CityTrees.Add(CityTree.Create(recordId, loc, nbhId, species, commonName, diameter, condition));
                    inserted++;
                    if (nbhId.HasValue) { treeCounts.TryGetValue(nbhId.Value, out var c); treeCounts[nbhId.Value] = c + count; }
                }
                catch { rejected++; }
            }
        }

        foreach (var (nbhId, count) in treeCounts)
        {
            var m = metrics.FirstOrDefault(x => x.NeighbourhoodId == nbhId);
            if (m == null) continue;
            m.TreeCount = count;
            var nbh = neighbourhoods.FirstOrDefault(x => x.Id == nbhId);
            if (nbh != null && nbh.AreaSqKm > 0)
                m.TreesPerSquareKm = count / nbh.AreaSqKm;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, updated, rejected);
    }

    private static string? GS(JsonElement r, string k) => r.TryGetProperty(k, out var p) && p.ValueKind != JsonValueKind.Null ? p.GetString() : null;
    private static int? GI(JsonElement r, string k) { if (!r.TryGetProperty(k, out var p) || p.ValueKind == JsonValueKind.Null) return null; if (p.ValueKind == JsonValueKind.String && int.TryParse(p.GetString(), out var i)) return i; if (p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out var n)) return n; return null; }
    private static double? GD(JsonElement r, string k) { if (!r.TryGetProperty(k, out var p) || p.ValueKind == JsonValueKind.Null) return null; if (p.ValueKind == JsonValueKind.String && double.TryParse(p.GetString(), out var d)) return d; if (p.ValueKind == JsonValueKind.Number) return p.GetDouble(); return null; }
    private static string Normalize(string value) => value.Trim().ToUpperInvariant();
    private static Guid? Near(List<Neighbourhood> n, double la, double lo) { Neighbourhood? b = null; double bd = double.MaxValue; foreach (var x in n) { var d = Dist(la, lo, x.CentroidLat, x.CentroidLng); if (d < bd) { bd = d; b = x; } } return b?.Id; }
    private static double Dist(double la1, double lo1, double la2, double lo2) { var dLa = (la2 - la1) * Math.PI / 180; var dLo = (lo2 - lo1) * Math.PI / 180; var a = Math.Sin(dLa / 2) * Math.Sin(dLa / 2) + Math.Cos(la1 * Math.PI / 180) * Math.Cos(la2 * Math.PI / 180) * Math.Sin(dLo / 2) * Math.Sin(dLo / 2); return 6371 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a)); }
}
