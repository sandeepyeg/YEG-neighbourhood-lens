using NetTopologySuite.Geometries;

namespace YegLens.Domain.Entities;

public class NaturalizedArea
{
    public Guid Id { get; private set; }
    public string SourceRecordId { get; private set; } = null!;
    public Guid? NeighbourhoodId { get; private set; }
    public MultiPolygon? Geometry { get; private set; }
    public double AreaSquareMetres { get; private set; }
    public string? AttributesJson { get; private set; }
    public DateTime? SourceUpdatedUtc { get; private set; }
    public DateTime ImportedUtc { get; private set; }

    private NaturalizedArea() { }

    public static NaturalizedArea Create(
        string sourceRecordId,
        MultiPolygon? geometry = null,
        Guid? neighbourhoodId = null,
        double areaSquareMetres = 0,
        DateTime? sourceUpdatedUtc = null,
        string? attributesJson = null)
    {
        return new NaturalizedArea
        {
            Id = Guid.CreateVersion7(),
            SourceRecordId = sourceRecordId,
            Geometry = geometry,
            NeighbourhoodId = neighbourhoodId,
            AreaSquareMetres = areaSquareMetres,
            SourceUpdatedUtc = sourceUpdatedUtc,
            ImportedUtc = DateTime.UtcNow,
            AttributesJson = attributesJson
        };
    }
}
