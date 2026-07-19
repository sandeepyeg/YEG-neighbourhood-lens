namespace YegLens.Contracts.Neighbourhoods;

public record NeighbourhoodListItem(
    string Id,
    string CityId,
    string Slug,
    string Name,
    string Ward,
    string NeighbourhoodType,
    bool IsResidential,
    double CentroidLat,
    double CentroidLng);

public record NeighbourhoodDetail(
    string Id,
    string CityId,
    string Slug,
    string Name,
    string Ward,
    string NeighbourhoodType,
    bool IsResidential,
    string Description,
    double AreaSqKm,
    NeighbourhoodHousingDto Housing,
    NeighbourhoodAmenitiesDto Amenities,
    NeighbourhoodDevelopmentDto Development,
    NeighbourhoodDisruptionsDto Disruptions,
    NeighbourhoodServiceRequestsDto ServiceRequests,
    NeighbourhoodPercentileDto Percentiles,
    NeighbourhoodSummaryDto? Summary,
    RecreationDto? Recreation = null,
    CommunityDto? Community = null,
    FamilyAmenitiesDto? FamilyAmenities = null,
    TransitDetailDto? Transit = null,
    CyclingDto? Cycling = null,
    GreenSpaceDto? GreenSpace = null,
    AccessibilityDto? Accessibility = null,
    WinterDto? Winter = null,
    PetsDto? Pets = null);

public record NeighbourhoodHousingDto(
    decimal MedianAssessedValue,
    decimal LowerQuartileValue,
    decimal UpperQuartileValue,
    int? MedianYearBuilt,
    double? GaragePercentage,
    double? SingleDetachedPercentage,
    double? RowHousePercentage,
    double? ApartmentPercentage,
    int ResidentialPropertyCount,
    int AssessmentYear,
    List<AssessmentTrendPointDto> AssessmentTrend);

public record AssessmentTrendPointDto(int Year, decimal MedianValue);

public record NeighbourhoodAmenitiesDto(
    int Parks,
    int Playgrounds,
    int AccessiblePlaygrounds,
    int Libraries,
    int LibrariesNearby,
    int Schools,
    int SchoolsNearby,
    int TransitStops,
    double TransitStopsPerSqKm,
    double? NearestLibraryKm);

public record NeighbourhoodDevelopmentDto(
    int BuildingPermits12Months,
    int BuildingPermits24Months,
    int DevelopmentPermits12Months,
    int UnitsAdded12Months,
    string Trend,
    List<string> TopCategories);

public record NeighbourhoodDisruptionsDto(
    List<DisruptionItemDto> Active);

public record DisruptionItemDto(
    string Id,
    string Type,
    string Description,
    string Street,
    string ActivityType,
    DateTime StartDate,
    DateTime? FinishDate,
    string Status);

public record NeighbourhoodServiceRequestsDto(
    List<ServiceRequestTrendDto> Trends);

public record ServiceRequestTrendDto(
    string Category,
    int RequestCount,
    double RequestsPerThousand,
    double CityAveragePerThousand);

public record NeighbourhoodPercentileDto(
    double Parks,
    double Playgrounds,
    double AccessiblePlaygrounds,
    double TransitStopsPerSqKm,
    double MedianAssessedValue,
    double MedianYearBuilt,
    double BuildingPermits12Months,
    double ActiveDisruptions,
    double RecreationFacility = 0,
    double SprayPark = 0,
    double SportsField = 0,
    double TransitStopsPlusLrt = 0,
    double BikeRoute = 0,
    double TreeDensity = 0,
    double NaturalizedArea = 0,
    double OffLeash = 0,
    double AccessibleAmenity = 0);

public record NeighbourhoodSummaryDto(
    string Overview,
    List<string> Strengths,
    List<string> Tradeoffs,
    List<string> RecentChanges,
    List<string> VerificationItems,
    string DataLimitations,
    bool IsAiGenerated);

public record SearchRequest(string Query);
public record SearchResult(List<NeighbourhoodListItem> Results);

public record PersonalFitRequest(
    string NeighbourhoodSlug,
    Dictionary<string, int> Priorities);

public record PersonalFitResponse(
    int Score,
    List<PersonalFitBreakdownDto> Breakdown);

public record PersonalFitBreakdownDto(
    string Label,
    double MetricValue,
    double Percentile,
    double Weight,
    double Contribution);

// Lifestyle expansion DTOs
public record RecreationDto(
    int FacilityCount,
    double? NearestMetres,
    List<AmenityItemDto> Facilities);

public record AmenityItemDto(
    string Name,
    string Type,
    string? Address,
    double? DistanceKm,
    bool IsAccessible);

public record CommunityDto(
    int HallCount,
    double? NearestHallMetres);

public record FamilyAmenitiesDto(
    int SprayParks,
    int OutdoorPools,
    int SportsFields,
    int TennisCourts,
    string? GreenShackInfo);

public record TransitDetailDto(
    int LrtStationCount,
    double? NearestLrtMetres,
    int BusStopCount,
    int RoutesNearby,
    string? ServiceInfo);

public record CyclingDto(
    double BikeRouteLengthKm,
    double? NearestRouteMetres,
    string StatusSummary);

public record GreenSpaceDto(
    int TreeCount,
    double TreesPerSqKm,
    double NaturalizedAreaPct,
    string Limitations);

public record AccessibilityDto(
    int AccessiblePlaygrounds,
    int AccessibleAmenities,
    int WashroomCount,
    string? HoursInfo);

public record WinterDto(
    int ActiveSnowRoutes,
    string? StatusSummary,
    DateTime? LastUpdated);

public record PetsDto(
    int LicensedDogs,
    int LicensedCats,
    double DogsPerThousand,
    double CatsPerThousand,
    int OffLeashCount,
    double? NearestOffLeashMetres);

public record DogBreedDto(
    string BreedName,
    int LicensedCount,
    DateTime SnapshotDate);

public record FacilityNoticeDto(
    string FacilityName,
    string NoticeType,
    string Title,
    DateTime StartUtc,
    DateTime? EndUtc,
    bool IsActive);
