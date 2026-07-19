namespace YegLens.Domain.Entities;

public class NeighbourhoodPercentile
{
    public Guid Id { get; private set; }
    public Guid NeighbourhoodId { get; private set; }
    public int MetricsVersion { get; private set; }
    public double ParksPercentile { get; set; }
    public double PlaygroundsPercentile { get; set; }
    public double AccessiblePlaygroundsPercentile { get; set; }
    public double TransitStopsPerSqKmPercentile { get; set; }
    public double MedianAssessedValuePercentile { get; set; }
    public double MedianYearBuiltPercentile { get; set; }
    public double BuildingPermits12MonthsPercentile { get; set; }
    public double ActiveDisruptionsPercentile { get; set; }
    public double RecreationFacilityPercentile { get; set; }
    public double SprayParkPercentile { get; set; }
    public double SportsFieldPercentile { get; set; }
    public double TransitStopsPlusLrtPercentile { get; set; }
    public double BikeRoutePercentile { get; set; }
    public double TreeDensityPercentile { get; set; }
    public double NaturalizedAreaPercentile { get; set; }
    public double OffLeashPercentile { get; set; }
    public double AccessibleAmenityPercentile { get; set; }
    public DateTime CalculatedUtc { get; set; }

    private NeighbourhoodPercentile() { }

    public static NeighbourhoodPercentile Create(Guid neighbourhoodId)
    {
        return new NeighbourhoodPercentile
        {
            Id = Guid.CreateVersion7(),
            NeighbourhoodId = neighbourhoodId,
            MetricsVersion = 1,
            CalculatedUtc = DateTime.UtcNow
        };
    }
}
