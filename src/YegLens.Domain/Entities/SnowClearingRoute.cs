using NetTopologySuite.Geometries;

namespace YegLens.Domain.Entities;

public class SnowClearingRoute
{
    public Guid Id { get; private set; }
    public string SourceRecordId { get; private set; } = null!;
    public string Status { get; private set; } = null!;
    public string RouteType { get; private set; } = null!;
    public Geometry? Geometry { get; private set; }
    public DateTime? StatusUpdatedUtc { get; private set; }
    public DateTime ImportedUtc { get; private set; }

    private SnowClearingRoute() { }

    public static SnowClearingRoute Create(
        string sourceRecordId,
        string status,
        string routeType,
        Geometry? geometry = null,
        DateTime? statusUpdatedUtc = null)
    {
        return new SnowClearingRoute
        {
            Id = Guid.CreateVersion7(),
            SourceRecordId = sourceRecordId,
            Status = status,
            RouteType = routeType,
            Geometry = geometry,
            StatusUpdatedUtc = statusUpdatedUtc,
            ImportedUtc = DateTime.UtcNow
        };
    }
}
