using NetTopologySuite.Geometries;

namespace YegLens.Domain.Entities;

public class Neighbourhood
{
    public Guid Id { get; private set; }
    public string CityNeighbourhoodId { get; private set; } = null!;
    public string Slug { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string? DescriptiveName { get; private set; }
    public string? Description { get; private set; }
    public string? NeighbourhoodType { get; private set; }
    public bool IsResidential { get; private set; }
    public string? Ward { get; private set; }
    public string? District { get; private set; }
    public MultiPolygon? Geometry { get; private set; }
    public string? GeometrySourceId { get; private set; }
    public DateOnly? GeometryEffectiveDate { get; private set; }
    public double AreaSqKm { get; private set; }
    public double CentroidLat { get; private set; }
    public double CentroidLng { get; private set; }
    public int GeometryVersion { get; private set; }
    public DateTime CreatedUtc { get; private set; }
    public DateTime UpdatedUtc { get; private set; }

    private Neighbourhood() { }

    public static Neighbourhood Create(
        string cityNeighbourhoodId,
        string name,
        string slug,
        string? descriptiveName,
        string? description,
        string? neighbourhoodType,
        bool isResidential,
        string? ward,
        string? district,
        MultiPolygon geometry,
        double areaSqKm,
        double centroidLat,
        double centroidLng,
        string geometrySourceId)
    {
        var utcNow = DateTime.UtcNow;
        return new Neighbourhood
        {
            Id = Guid.CreateVersion7(),
            CityNeighbourhoodId = cityNeighbourhoodId,
            Name = name,
            Slug = slug,
            DescriptiveName = descriptiveName,
            Description = description,
            NeighbourhoodType = neighbourhoodType,
            IsResidential = isResidential,
            Ward = ward,
            District = district,
            Geometry = geometry,
            AreaSqKm = areaSqKm,
            CentroidLat = centroidLat,
            CentroidLng = centroidLng,
            GeometrySourceId = geometrySourceId,
            GeometryVersion = 1,
            CreatedUtc = utcNow,
            UpdatedUtc = utcNow
        };
    }

    public void UpdateFromImport(
        string name,
        string slug,
        string? descriptiveName,
        string? description,
        string? ward,
        string? district,
        MultiPolygon geometry,
        double areaSqKm,
        double centroidLat,
        double centroidLng,
        string geometrySourceId)
    {
        Name = name;
        Slug = slug;
        DescriptiveName = descriptiveName;
        Description = description;
        Ward = ward;
        District = district;
        Geometry = geometry;
        AreaSqKm = areaSqKm;
        CentroidLat = centroidLat;
        CentroidLng = centroidLng;
        GeometrySourceId = geometrySourceId;
        GeometryVersion++;
        UpdatedUtc = DateTime.UtcNow;
    }
}
