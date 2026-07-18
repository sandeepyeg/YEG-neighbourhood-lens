namespace YegLens.Domain.Entities;

public class NeighbourhoodCurrentMetric
{
    public Guid Id { get; private set; }
    public Guid NeighbourhoodId { get; private set; }
    public int MetricsVersion { get; private set; }
    public int ParksCount { get; set; }
    public int PlaygroundsCount { get; set; }
    public int AccessiblePlaygroundsCount { get; set; }
    public int LibrariesCount { get; set; }
    public int LibrariesNearbyCount { get; set; }
    public int SchoolsCount { get; set; }
    public int SchoolsNearbyCount { get; set; }
    public int TransitStopsCount { get; set; }
    public double TransitStopsPerSqKm { get; set; }
    public double? NearestLibraryKm { get; set; }
    public int BuildingPermits12Months { get; set; }
    public int DevelopmentPermits12Months { get; set; }
    public int UnitsAdded12Months { get; set; }
    public int ActiveDisruptionCount { get; set; }
    public DateTime CalculatedUtc { get; set; }

    private NeighbourhoodCurrentMetric() { }

    public static NeighbourhoodCurrentMetric Create(Guid neighbourhoodId)
    {
        return new NeighbourhoodCurrentMetric
        {
            Id = Guid.CreateVersion7(),
            NeighbourhoodId = neighbourhoodId,
            MetricsVersion = 1,
            CalculatedUtc = DateTime.UtcNow
        };
    }
}
