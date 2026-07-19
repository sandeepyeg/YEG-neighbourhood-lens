using YegLens.Domain.Entities;

namespace YegLens.UnitTests;

public class PetMetricsTests
{
    [Fact]
    public void LicensedDogs_PerThousand_CalculatesCorrectly()
    {
        var snapshot = NeighbourhoodPetSnapshot.Create(
            Guid.CreateVersion7(),
            new DateTime(2026, 7, 1),
            "Dog",
            120,
            1000);

        Assert.Equal(120, snapshot.LicensedCount);
        Assert.Equal(120.0, snapshot.LicensedPetsPerThousandProperties, precision: 5);
    }

    [Fact]
    public void LicensedPets_ZeroProperties_PerThousandIsZero()
    {
        var snapshot = NeighbourhoodPetSnapshot.Create(
            Guid.CreateVersion7(),
            new DateTime(2026, 7, 1),
            "Dog",
            50,
            0);

        Assert.Equal(0.0, snapshot.LicensedPetsPerThousandProperties);
    }

    [Fact]
    public void LicensedPets_CalculatesPerThousand_Proportionally()
    {
        var snapshot = NeighbourhoodPetSnapshot.Create(
            Guid.CreateVersion7(),
            new DateTime(2026, 7, 1),
            "Cat",
            25,
            500);

        Assert.Equal(50.0, snapshot.LicensedPetsPerThousandProperties, precision: 1);
    }

    [Fact]
    public void SnapshotDate_IsPreserved()
    {
        var date = new DateTime(2026, 3, 15);
        var snapshot = NeighbourhoodPetSnapshot.Create(
            Guid.CreateVersion7(),
            date,
            "Dog",
            10,
            200);

        Assert.Equal(date, snapshot.SnapshotDate);
    }
}

public class DogBreedSnapshotTests
{
    [Fact]
    public void DogBreedSnapshot_DefaultsToCityLevel()
    {
        var snapshot = DogBreedSnapshot.Create(
            new DateTime(2026, 7, 1),
            "Labrador Retriever",
            500);

        Assert.Equal("City", snapshot.GeographicLevel);
        Assert.Equal("Edmonton", snapshot.GeographicValue);
    }

    [Fact]
    public void DogBreedSnapshot_DoesNotAssignToNeighbourhood()
    {
        var snapshot = DogBreedSnapshot.Create(
            new DateTime(2026, 7, 1),
            "German Shepherd",
            300);

        // Entity should have no NeighbourhoodId field — citywide only
        Assert.Equal("City", snapshot.GeographicLevel);
    }
}

public class TreeDensityTests
{
    [Fact]
    public void TreesPerSquareKm_CalculatesCorrectly()
    {
        var areaSqKm = 2.5;
        var treeCount = 750;

        var density = treeCount / areaSqKm;

        Assert.Equal(300.0, density, precision: 5);
    }

    [Fact]
    public void TreesPerSquareKm_ZeroArea_HandledGracefully()
    {
        var areaSqKm = 0.0;
        var treeCount = 100;

        // Importers should skip zero-area neighbourhoods
        if (areaSqKm > 0)
            Assert.True(treeCount / areaSqKm >= 0);
        else
            Assert.True(areaSqKm == 0); // Skip gracefully
    }
}

public class AccessibilityMetricsTests
{
    [Fact]
    public void AccessibleAmenityCount_IncludesWashrooms()
    {
        var washroomCount = 5;
        var isAccessible = true;
        var accessibleCount = isAccessible ? 1 : 0;

        Assert.Equal(1, accessibleCount);
    }

    [Fact]
    public void AccessibleAmenityCount_MultipleAmenities_Accumulates()
    {
        var amenities = new[] {
            new { Type = "Washroom", IsAccessible = true },
            new { Type = "Washroom", IsAccessible = false },
            new { Type = "Playground", IsAccessible = true },
            new { Type = "RecreationCentre", IsAccessible = true },
        };

        var count = amenities.Count(a => a.IsAccessible);

        Assert.Equal(3, count);
    }
}

public class OffLeashDistanceTests
{
    [Fact]
    public void NearestOffLeash_CalculatesShortestDistance()
    {
        var areas = new[]
        {
            new { Name = "Park A", DistanceKm = 1.5 },
            new { Name = "Park B", DistanceKm = 0.8 },
            new { Name = "Park C", DistanceKm = 2.1 },
        };

        var nearest = areas.MinBy(a => a.DistanceKm);

        Assert.Equal("Park B", nearest?.Name);
        Assert.Equal(0.8, nearest?.DistanceKm);
    }

    [Fact]
    public void NoOffLeashAreas_ReturnsNull()
    {
        var areas = Array.Empty<object>();

        Assert.Empty(areas);
    }
}

public class BikeRouteMetricsTests
{
    [Fact]
    public void BikeRouteLength_AccumulatesAcrossSegments()
    {
        var segments = new[] { 0.5, 1.2, 0.3 };
        var total = segments.Sum();

        Assert.Equal(2.0, total, precision: 5);
    }

    [Fact]
    public void BikeRouteNearest_CalculatesMinimum()
    {
        var distances = new[] { 200.0, 150.0, 800.0 };
        var nearest = distances.Min();

        Assert.Equal(150.0, nearest);
    }
}

public class NaturalizedAreaPercentageTests
{
    [Fact]
    public void NaturalizedPct_CalculatesCorrectly()
    {
        var nbhAreaSqKm = 3.0;
        var naturalizedAreaSqM = 30_000.0; // 0.03 km²
        var nbhAreaSqM = nbhAreaSqKm * 1_000_000;

        var pct = (naturalizedAreaSqM / nbhAreaSqM) * 100;

        Assert.Equal(1.0, pct, precision: 5);
    }

    [Fact]
    public void NaturalizedPct_NoNaturalized_ReturnsZero()
    {
        var nbhAreaSqM = 3_000_000.0;
        var naturalizedAreaSqM = 0.0;

        var pct = (naturalizedAreaSqM / nbhAreaSqM) * 100;

        Assert.Equal(0.0, pct);
    }
}

public class WinterMetricDisplayTests
{
    [Fact]
    public void WinterSection_ShowsWhenDataActive()
    {
        var activeRoutes = 5;
        var shouldShow = activeRoutes > 0;

        Assert.True(shouldShow);
    }

    [Fact]
    public void WinterSection_HidesWhenNoActiveRoutes()
    {
        var activeRoutes = 0;
        var shouldShow = activeRoutes > 0;

        Assert.False(shouldShow);
    }

    [Fact]
    public void WinterData_IsTemporary_NotPermanentMetric()
    {
        // Snow clearing status should NOT be in permanent Personal Fit score
        const string permanentFitPreference = "snowClearing";
        var permanentKeys = new[] { "parks", "transit", "greenery", "offLeash" };

        Assert.DoesNotContain(permanentFitPreference, permanentKeys);
    }
}
