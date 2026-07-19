using YegLens.Application.Interfaces;

namespace YegLens.Infrastructure.Data;

public class DeterministicNeighbourhoodSummaryGenerator : INeighbourhoodSummaryGenerator
{
    public Task<NeighbourhoodSummaryResult> GenerateAsync(
        NeighbourhoodSummaryInput input,
        CancellationToken cancellationToken)
    {
        var strengths = new List<string>();
        var tradeoffs = new List<string>();

        if (input.Amenities.TransitStopsPerSquareKm > 30)
            strengths.Add($"High transit access with {input.Amenities.TransitStopsPerSquareKm:F1} stops per square kilometre");
        else if (input.Amenities.TransitStopsPerSquareKm < 15)
            tradeoffs.Add($"Lower transit density at {input.Amenities.TransitStopsPerSquareKm:F1} stops per square kilometre");

        if (input.Amenities.Parks >= 8)
            strengths.Add($"{input.Amenities.Parks} parks within the neighbourhood");
        else if (input.Amenities.Parks < 5)
            tradeoffs.Add($"Limited park access with {input.Amenities.Parks} parks");

        if (input.Housing.MedianYearBuilt >= 2010)
            strengths.Add($"Newer housing stock - median build year {input.Housing.MedianYearBuilt}");
        else if (input.Housing.MedianYearBuilt > 0 && input.Housing.MedianYearBuilt < 1980)
            tradeoffs.Add($"Older housing stock - median build year {input.Housing.MedianYearBuilt}");

        if (input.Development.Trend == "increasing")
            strengths.Add("Development activity is increasing — the neighbourhood continues to grow");
        else if (input.Development.Trend == "decreasing")
            tradeoffs.Add("Development activity is decreasing — the neighbourhood may be approaching build-out");

        if (input.Amenities.AccessiblePlaygrounds >= 3)
            strengths.Add($"{input.Amenities.AccessiblePlaygrounds} accessible playgrounds");

        var overview = BuildOverview(input, strengths, tradeoffs);

        return Task.FromResult(new NeighbourhoodSummaryResult(
            overview,
            strengths.ToArray(),
            tradeoffs.ToArray(),
            Array.Empty<string>(),
            new[] { "Verify school attendance boundaries with EPSB", "Confirm transit frequency for your commute", "Check construction timelines for active disruptions" },
            "This summary was generated deterministically from aggregate data. Verify all information with official sources before making housing decisions.",
            false));
    }

    private static string BuildOverview(NeighbourhoodSummaryInput input, List<string> strengths, List<string> tradeoffs)
    {
        var parts = new List<string>();
        parts.Add($"{input.Neighbourhood} is a");

        if (input.Housing.MedianYearBuilt >= 2010)
            parts.Add("newer");
        else if (input.Housing.MedianYearBuilt >= 1980)
            parts.Add("established");
        else if (input.Housing.MedianYearBuilt > 0)
            parts.Add("mature");
        else
            parts.Add("residential");

        parts.Add("Edmonton neighbourhood with");

        if (input.Amenities.TransitStopsPerSquareKm > 30)
            parts.Add("strong transit access,");
        else
            parts.Add("moderate transit access,");

        parts.Add($"a median assessed value of ${input.Housing.MedianAssessment:N0},");

        if (input.Development.BuildingPermits12Months > 100)
            parts.Add("and active development.");
        else if (input.Development.BuildingPermits12Months > 40)
            parts.Add("and steady development activity.");
        else
            parts.Add("and modest development activity.");

        return string.Join(" ", parts);
    }
}
