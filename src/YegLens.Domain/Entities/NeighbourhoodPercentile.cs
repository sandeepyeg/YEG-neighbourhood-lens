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
