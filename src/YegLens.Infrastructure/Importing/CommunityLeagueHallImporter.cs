using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NetTopologySuite.Geometries;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Domain.Enums;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class CommunityLeagueHallImporter : BaseImporter
{
    private readonly YegLensDbContext _db;
    private static readonly GeometryFactory GeometryFactory = new(new PrecisionModel(), 4326);

    public CommunityLeagueHallImporter(ISocrataClient socrata, ILogger<CommunityLeagueHallImporter> logger,
        IMessageBus messageBus, YegLensDbContext db)
        : base(socrata, logger, messageBus)
    {
        _db = db;
    }

    public override string DatasetKey => "community_league_halls";

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var neighbourhoods = await _db.Neighbourhoods.Where(n => n.IsResidential).ToListAsync(cancellationToken);

        var existingRows = await _db.Amenities
            .Where(a => a.SourceKey == DatasetKey)
            .Select(a => a.SourceRecordId)
            .ToListAsync(cancellationToken);
        var existingSet = existingRows.ToHashSet();

        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);
        foreach (var m in metrics) { m.CommunityHallCount = 0; m.NearestCommunityHallMetres = null; }

        var fetched = 0; var inserted = 0; var updated = 0; var rejected = 0;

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

                    var name = GetString(record, "league_name") ?? GetString(record, "name") ?? "Unknown Hall";
                    var lat = GetDouble(record, "latitude");
                    var lng = GetDouble(record, "longitude");
                    var address = GetString(record, "address");

                    Point? location = null;
                    if (lat.HasValue && lng.HasValue)
                        location = GeometryFactory.CreatePoint(new Coordinate(lng.Value, lat.Value));

                    Guid? nbhId = null;
                    if (lat.HasValue && lng.HasValue)
                        nbhId = FindNearest(neighbourhoods, lat.Value, lng.Value);

                    _db.Amenities.Add(Amenity.Create(recordId, DatasetKey, AmenityType.CommunityLeagueHall.ToString(),
                        name, location, nbhId, address,
                        attributesJson: JsonSerializer.Serialize(record)));
                    inserted++;

                    if (nbhId.HasValue)
                    {
                        var metric = metrics.FirstOrDefault(m => m.NeighbourhoodId == nbhId.Value);
                        if (metric != null)
                        {
                            metric.CommunityHallCount++;
                            var distKm = DistanceKm(lat!.Value, lng!.Value,
                                neighbourhoods.First(n => n.Id == nbhId.Value).CentroidLat,
                                neighbourhoods.First(n => n.Id == nbhId.Value).CentroidLng);
                            if (metric.NearestCommunityHallMetres == null || distKm * 1000 < metric.NearestCommunityHallMetres)
                                metric.NearestCommunityHallMetres = distKm * 1000;
                        }
                    }
                }
                catch { rejected++; }
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, updated, rejected);
    }

    private static string? GetString(JsonElement r, string k) =>
        r.TryGetProperty(k, out var p) && p.ValueKind != JsonValueKind.Null ? p.GetString() : null;

    private static double? GetDouble(JsonElement record, string key)
    {
        if (!record.TryGetProperty(key, out var prop) || prop.ValueKind == JsonValueKind.Null) return null;
        if (prop.ValueKind == JsonValueKind.String && double.TryParse(prop.GetString(), out var d)) return d;
        if (prop.ValueKind == JsonValueKind.Number) return prop.GetDouble();
        return null;
    }

    private static Guid? FindNearest(List<Neighbourhood> nbh, double lat, double lng)
    {
        Neighbourhood? best = null; double bestD = double.MaxValue;
        foreach (var n in nbh) { var d = DistanceKm(lat, lng, n.CentroidLat, n.CentroidLng); if (d < bestD) { bestD = d; best = n; } }
        return best?.Id;
    }

    private static double DistanceKm(double lat1, double lng1, double lat2, double lng2)
    {
        var dLat = (lat2 - lat1) * Math.PI / 180; var dLng = (lng2 - lng1) * Math.PI / 180;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + Math.Cos(lat1 * Math.PI / 180) * Math.Cos(lat2 * Math.PI / 180) * Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
        return 6371 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }
}
