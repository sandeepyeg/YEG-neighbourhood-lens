using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NetTopologySuite.Geometries;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Domain.Enums;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class RecreationFacilityImporter : BaseImporter
{
    private readonly YegLensDbContext _db;
    private static readonly GeometryFactory GeometryFactory = new(new PrecisionModel(), 4326);

    public RecreationFacilityImporter(ISocrataClient socrata, ILogger<RecreationFacilityImporter> logger,
        IMessageBus messageBus, YegLensDbContext db)
        : base(socrata, logger, messageBus)
    {
        _db = db;
    }

    public override string DatasetKey => "recreation_facilities";

    protected override bool RequiresUsableRecords => true;

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        ValidateColumns(metadata, "facility_name", "facility_type", "latitude", "longitude");

        var neighbourhoods = await _db.Neighbourhoods
            .Where(n => n.IsResidential)
            .ToListAsync(cancellationToken);

        var existingAmenities = await _db.Amenities
            .Where(a => a.SourceKey == DatasetKey)
            .ToDictionaryAsync(a => a.SourceRecordId, a => a, cancellationToken);

        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);
        foreach (var m in metrics)
        {
            m.RecreationFacilityCount = 0;
            m.NearestRecreationFacilityMetres = null;
        }

        var fetched = 0;
        var inserted = 0;
        var updated = 0;
        var rejected = 0;

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 5000, cancellationToken))
        {
            var records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();
            fetched += records.Count;

            foreach (var record in records)
            {
                try
                {
                    var recordId = GetString(record, ":id") ?? Guid.NewGuid().ToString();
                    var name = GetString(record, "facility_name") ?? "Unknown";
                    var facilityType = GetString(record, "facility_type") ?? "";
                    var lat = GetDouble(record, "latitude");
                    var lng = GetDouble(record, "longitude");
                    var address = GetString(record, "address");
                    var isAccessible = GetString(record, "wheelchair_accessible") == "Y";

                    var amenityType = MapFacilityType(facilityType);

                    Point? location = null;
                    if (lat.HasValue && lng.HasValue)
                        location = GeometryFactory.CreatePoint(new Coordinate(lng.Value, lat.Value));

                    Guid? neighbourhoodId = null;
                    if (location != null)
                    {
                        neighbourhoodId = FindNearestNeighbourhoodId(neighbourhoods, lat!.Value, lng!.Value);
                    }

                    if (existingAmenities.TryGetValue(recordId, out var existing))
                    {
                        // Update existing — only if it's a simple reconstruction scenario
                        existingAmenities.Remove(recordId);
                        _db.Amenities.Remove(existing);
                    }

                    var amenity = Amenity.Create(
                        recordId, DatasetKey, amenityType.ToString(), name,
                        location, neighbourhoodId, address, isAccessible,
                        attributesJson: JsonSerializer.Serialize(record));
                    _db.Amenities.Add(amenity);
                    inserted++;

                    if (neighbourhoodId.HasValue)
                    {
                        var metric = metrics.FirstOrDefault(m => m.NeighbourhoodId == neighbourhoodId.Value);
                        if (metric != null)
                        {
                            metric.RecreationFacilityCount++;
                            var distKm = DistanceKm(lat ?? 0, lng ?? 0,
                                neighbourhoods.First(n => n.Id == neighbourhoodId.Value).CentroidLat,
                                neighbourhoods.First(n => n.Id == neighbourhoodId.Value).CentroidLng);
                            if (metric.NearestRecreationFacilityMetres == null ||
                                distKm * 1000 < metric.NearestRecreationFacilityMetres)
                                metric.NearestRecreationFacilityMetres = distKm * 1000;
                        }
                    }
                }
                catch { rejected++; }
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, updated, rejected);
    }

    private static AmenityType MapFacilityType(string type) => type switch
    {
        "Recreation Centre" => AmenityType.RecreationCentre,
        "Arena" => AmenityType.Arena,
        "Indoor Pool" => AmenityType.IndoorPool,
        "Outdoor Pool" => AmenityType.OutdoorPool,
        "Fitness" or "Leisure Centre" => AmenityType.FitnessLeisure,
        "Attraction" => AmenityType.CityAttraction,
        _ => AmenityType.RecreationCentre
    };

    private static string? GetString(JsonElement record, string key) =>
        record.TryGetProperty(key, out var prop) && prop.ValueKind != JsonValueKind.Null ? prop.GetString() : null;

    private static double? GetDouble(JsonElement record, string key)
    {
        if (!record.TryGetProperty(key, out var prop)) return null;
        if (prop.ValueKind == JsonValueKind.Null) return null;
        if (prop.ValueKind == JsonValueKind.String)
        {
            var s = prop.GetString();
            return double.TryParse(s, out var d) ? d : null;
        }
        if (prop.ValueKind == JsonValueKind.Number)
            return prop.GetDouble();
        return null;
    }

    private static Guid? FindNearestNeighbourhoodId(List<Neighbourhood> neighbourhoods, double lat, double lng)
    {
        Neighbourhood? nearest = null;
        double nearestDist = double.MaxValue;
        foreach (var n in neighbourhoods)
        {
            var d = DistanceKm(lat, lng, n.CentroidLat, n.CentroidLng);
            if (d < nearestDist) { nearestDist = d; nearest = n; }
        }
        return nearest?.Id;
    }

    private static double DistanceKm(double lat1, double lng1, double lat2, double lng2)
    {
        var dLat = (lat2 - lat1) * Math.PI / 180;
        var dLng = (lng2 - lng1) * Math.PI / 180;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1 * Math.PI / 180) * Math.Cos(lat2 * Math.PI / 180) *
                Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
        return 6371 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }
}
