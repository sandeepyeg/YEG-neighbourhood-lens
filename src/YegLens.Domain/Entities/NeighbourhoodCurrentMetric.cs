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
    public int RecreationFacilityCount { get; set; }
    public double? NearestRecreationFacilityMetres { get; set; }
    public int CommunityHallCount { get; set; }
    public double? NearestCommunityHallMetres { get; set; }
    public int SprayParkCount { get; set; }
    public int OutdoorPoolCount { get; set; }
    public int SportsFieldCount { get; set; }
    public int TennisCourtCount { get; set; }
    public int PublicWashroomCount { get; set; }
    public int AccessibleAmenityCount { get; set; }
    public int LrtStationCount { get; set; }
    public double? NearestLrtStationMetres { get; set; }
    public int TransitRoutesNearby { get; set; }
    public double BikeRouteLengthKm { get; set; }
    public double? NearestBikeRouteMetres { get; set; }
    public int TreeCount { get; set; }
    public double TreesPerSquareKm { get; set; }
    public double NaturalizedAreaPercentage { get; set; }
    public int OffLeashAreaCount { get; set; }
    public double? NearestOffLeashAreaMetres { get; set; }
    public int LicensedDogCount { get; set; }
    public int LicensedCatCount { get; set; }
    public double LicensedDogsPerThousandProperties { get; set; }
    public double LicensedCatsPerThousandProperties { get; set; }
    public int ActiveFacilityNoticeCount { get; set; }
    public int ActiveTrailClosureCount { get; set; }
    public int ActiveSnowRouteCount { get; set; }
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
