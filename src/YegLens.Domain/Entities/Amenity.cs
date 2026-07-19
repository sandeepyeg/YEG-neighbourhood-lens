namespace YegLens.Domain.Entities;

public class Amenity
{
    public Guid Id { get; private set; }
    public string SourceRecordId { get; private set; } = null!;
    public string SourceKey { get; private set; } = null!;
    public string AmenityType { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public Guid? NeighbourhoodId { get; private set; }
    public NetTopologySuite.Geometries.Point? Location { get; private set; }
    public string? Address { get; private set; }
    public bool IsAccessible { get; private set; }
    public bool IsSeasonal { get; private set; }
    public string? OperatingHoursJson { get; private set; }
    public string? AttributesJson { get; private set; }
    public DateTime? SourceUpdatedUtc { get; private set; }
    public DateTime ImportedUtc { get; private set; }

    private Amenity() { }

    public static Amenity Create(
        string sourceRecordId,
        string sourceKey,
        string amenityType,
        string name,
        NetTopologySuite.Geometries.Point? location = null,
        Guid? neighbourhoodId = null,
        string? address = null,
        bool isAccessible = false,
        bool isSeasonal = false,
        string? operatingHoursJson = null,
        string? attributesJson = null,
        DateTime? sourceUpdatedUtc = null)
    {
        return new Amenity
        {
            Id = Guid.CreateVersion7(),
            SourceRecordId = sourceRecordId,
            SourceKey = sourceKey,
            AmenityType = amenityType,
            Name = name,
            Location = location,
            NeighbourhoodId = neighbourhoodId,
            Address = address,
            IsAccessible = isAccessible,
            IsSeasonal = isSeasonal,
            OperatingHoursJson = operatingHoursJson,
            AttributesJson = attributesJson,
            SourceUpdatedUtc = sourceUpdatedUtc,
            ImportedUtc = DateTime.UtcNow
        };
    }
}
