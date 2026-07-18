namespace YegLens.Application.Interfaces;

public interface INeighbourhoodSummaryGenerator
{
    Task<NeighbourhoodSummaryResult> GenerateAsync(
        NeighbourhoodSummaryInput input,
        CancellationToken cancellationToken);
}

public record NeighbourhoodSummaryInput(
    string Neighbourhood,
    string DataAsOf,
    HousingInput Housing,
    AmenitiesInput Amenities,
    DevelopmentInput Development,
    DisruptionsInput Disruptions,
    List<ServiceRequestInput> ServiceRequests);

public record HousingInput(
    decimal MedianAssessment,
    int MedianYearBuilt);

public record AmenitiesInput(
    int Parks,
    int Playgrounds,
    int AccessiblePlaygrounds,
    double TransitStopsPerSquareKm);

public record DevelopmentInput(
    int BuildingPermits12Months,
    string Trend);

public record DisruptionsInput(int Active);

public record ServiceRequestInput(
    string Category,
    double RequestsPerThousandProperties);

public record NeighbourhoodSummaryResult(
    string Overview,
    string[] Strengths,
    string[] Tradeoffs,
    string[] RecentChanges,
    string[] VerificationItems,
    string DataLimitations,
    bool IsAiGenerated);
