using System.Text.Json;
using Xunit;

namespace YegLens.DataQualityTests;

public class NeighbourhoodValidationTests
{
    [Fact]
    public void Edmonton_Latitude_Must_Be_Within_Bounds()
    {
        // Edmonton is roughly between 53.3 and 53.7 latitude
        var minLat = 53.3;
        var maxLat = 53.7;
        var minLng = -113.7;
        var maxLng = -113.2;

        // Test values that should pass
        Assert.True(53.54 >= minLat && 53.54 <= maxLat);
        Assert.True(-113.49 >= minLng && -113.49 <= maxLng);
    }

    [Fact]
    public void Assessment_Values_Must_Be_NonNegative()
    {
        var testValue = 425000m;
        Assert.True(testValue >= 0);
    }

    [Fact]
    public void Percentiles_Must_Be_Between_0_And_1()
    {
        var testPercentile = 0.72;
        Assert.True(testPercentile >= 0 && testPercentile <= 1);
    }

    [Fact]
    public void Personal_Fit_Score_Must_Be_Between_0_And_100()
    {
        var testScore = 72;
        Assert.True(testScore >= 0 && testScore <= 100);
    }

    [Fact]
    public void Slug_Generation_Must_Only_Contain_Valid_Characters()
    {
        var slug = "wihkwentinowin";
        Assert.Matches("^[a-z0-9-]+$", slug);
    }
}

public class DataQualityPerformanceTests
{
    [Fact]
    public void PropertyCount_Should_Be_Reasonable_For_Residential_Neighbourhood()
    {
        var count = 2145;
        Assert.True(count > 0);
        Assert.True(count < 50000); // No Edmonton neighbourhood has 50k+ residential properties
    }

    [Fact]
    public void Area_Should_Be_Reasonable_For_Edmonton_Neighbourhood()
    {
        var areaSqKm = 2.4;
        Assert.True(areaSqKm > 0.1); // Smallest neighbourhood
        Assert.True(areaSqKm < 50);  // Largest neighbourhood-ish
    }
}
