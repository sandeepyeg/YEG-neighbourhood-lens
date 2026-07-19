using NetTopologySuite.Geometries;

namespace YegLens.Domain.Entities;

public class CityTree
{
    public Guid Id { get; private set; }
    public string SourceRecordId { get; private set; } = null!;
    public Guid? NeighbourhoodId { get; private set; }
    public Point? Location { get; private set; }
    public string? Species { get; private set; }
    public string? CommonName { get; private set; }
    public double? Diameter { get; private set; }
    public string? Condition { get; private set; }
    public DateTime? SourceUpdatedUtc { get; private set; }
    public DateTime ImportedUtc { get; private set; }

    private CityTree() { }

    public static CityTree Create(
        string sourceRecordId,
        Point? location = null,
        Guid? neighbourhoodId = null,
        string? species = null,
        string? commonName = null,
        double? diameter = null,
        string? condition = null,
        DateTime? sourceUpdatedUtc = null)
    {
        return new CityTree
        {
            Id = Guid.CreateVersion7(),
            SourceRecordId = sourceRecordId,
            Location = location,
            NeighbourhoodId = neighbourhoodId,
            Species = species,
            CommonName = commonName,
            Diameter = diameter,
            Condition = condition,
            SourceUpdatedUtc = sourceUpdatedUtc,
            ImportedUtc = DateTime.UtcNow
        };
    }
}
