using NetTopologySuite.Geometries;

namespace YegLens.Domain.Entities;

public class BikeRouteSegment
{
    public Guid Id { get; private set; }
    public string SourceRecordId { get; private set; } = null!;
    public string RouteType { get; private set; } = null!;
    public string Status { get; private set; } = null!;
    public MultiLineString? Geometry { get; private set; }
    public double LengthMetres { get; private set; }
    public DateTime? SourceUpdatedUtc { get; private set; }
    public DateTime ImportedUtc { get; private set; }
    public string? AttributesJson { get; private set; }

    private BikeRouteSegment() { }

    public static BikeRouteSegment Create(
        string sourceRecordId,
        string routeType,
        string status,
        MultiLineString? geometry = null,
        double lengthMetres = 0,
        DateTime? sourceUpdatedUtc = null,
        string? attributesJson = null)
    {
        return new BikeRouteSegment
        {
            Id = Guid.CreateVersion7(),
            SourceRecordId = sourceRecordId,
            RouteType = routeType,
            Status = status,
            Geometry = geometry,
            LengthMetres = lengthMetres,
            SourceUpdatedUtc = sourceUpdatedUtc,
            ImportedUtc = DateTime.UtcNow,
            AttributesJson = attributesJson
        };
    }
}
