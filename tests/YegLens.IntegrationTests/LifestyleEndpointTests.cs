using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using YegLens.Contracts.Neighbourhoods;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.IntegrationTests;

[Collection("InMemoryTests")]
public class LifestyleEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public LifestyleEndpointTests(WebApplicationFactory<Program> factory)
    {
        Environment.SetEnvironmentVariable("UseInMemoryDatabase", "true");
        Environment.SetEnvironmentVariable("Redis:ConnectionString", "localhost:6379,abortConnect=false");

        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var sp = services.BuildServiceProvider();
                using var scope = sp.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<YegLensDbContext>();
                db.Database.EnsureDeleted();
                db.Database.EnsureCreated();
                SeedDatabase(db);
            });
        });
    }

    private static void SeedDatabase(YegLensDbContext db)
    {
        var nbh = Neighbourhood.Create(
            "2010", "Garneau Life", "garneau-life", "Test Descriptive", "Test Description",
            "Residential", true, "Ward 8", "District 4",
            null!, 1.5, 53.523, -113.521, "65fr-66s6");

        db.Neighbourhoods.Add(nbh);

        var metrics = NeighbourhoodCurrentMetric.Create(nbh.Id);
        metrics.ParksCount = 5;
        metrics.PlaygroundsCount = 2;
        metrics.TransitStopsPerSqKm = 12.4;
        metrics.RecreationFacilityCount = 3;
        metrics.NearestRecreationFacilityMetres = 450;
        metrics.CommunityHallCount = 1;
        metrics.NearestCommunityHallMetres = 800;
        metrics.SprayParkCount = 2;
        metrics.OutdoorPoolCount = 1;
        metrics.SportsFieldCount = 4;
        metrics.TennisCourtCount = 2;
        metrics.LrtStationCount = 1;
        metrics.NearestLrtStationMetres = 600;
        metrics.TransitStopsCount = 25;
        metrics.TransitRoutesNearby = 8;
        metrics.BikeRouteLengthKm = 3.5;
        metrics.NearestBikeRouteMetres = 200;
        metrics.TreeCount = 450;
        metrics.TreesPerSquareKm = 300;
        metrics.NaturalizedAreaPercentage = 2.5;
        metrics.PublicWashroomCount = 3;
        metrics.AccessibleAmenityCount = 5;
        metrics.LicensedDogCount = 180;
        metrics.LicensedCatCount = 65;
        metrics.LicensedDogsPerThousandProperties = 120;
        metrics.LicensedCatsPerThousandProperties = 43;
        metrics.OffLeashAreaCount = 2;
        metrics.NearestOffLeashAreaMetres = 950;
        db.NeighbourhoodCurrentMetrics.Add(metrics);

        var percentile = NeighbourhoodPercentile.Create(nbh.Id);
        db.NeighbourhoodPercentiles.Add(percentile);

        var assessment = PropertyAssessmentAggregate.Create(
            nbh.Id, 2026, 1200, 450000m, 380000m, 550000m,
            1975, 65.2, 40.0, 10.0, 50.0, 1200);
        db.PropertyAssessmentAggregates.Add(assessment);

        db.SaveChanges();
    }

    private record ApiResponse<T>(T Data, object Metadata);

    [Fact]
    public async Task RecreationEndpoint_ReturnsExpectedData()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/v1/neighbourhoods/garneau-life/recreation");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<RecreationDto>>();
        Assert.NotNull(result?.Data);
        Assert.Equal(3, result.Data.FacilityCount);
        Assert.Equal(450, result.Data.NearestMetres);
    }

    [Fact]
    public async Task CommunityEndpoint_ReturnsExpectedData()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/v1/neighbourhoods/garneau-life/community");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<CommunityDto>>();
        Assert.NotNull(result?.Data);
        Assert.Equal(1, result.Data.HallCount);
        Assert.Equal(800, result.Data.NearestHallMetres);
    }

    [Fact]
    public async Task FamilyAmenitiesEndpoint_ReturnsExpectedData()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/v1/neighbourhoods/garneau-life/family-amenities");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<FamilyAmenitiesDto>>();
        Assert.NotNull(result?.Data);
        Assert.Equal(2, result.Data.SprayParks);
        Assert.Equal(1, result.Data.OutdoorPools);
    }

    [Fact]
    public async Task TransitEndpoint_ReturnsExpectedData()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/v1/neighbourhoods/garneau-life/transit");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<TransitDetailDto>>();
        Assert.NotNull(result?.Data);
        Assert.Equal(1, result.Data.LrtStationCount);
        Assert.Equal(600, result.Data.NearestLrtMetres);
        Assert.Equal(8, result.Data.RoutesNearby);
    }

    [Fact]
    public async Task CyclingEndpoint_ReturnsExpectedData()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/v1/neighbourhoods/garneau-life/cycling");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<CyclingDto>>();
        Assert.NotNull(result?.Data);
        Assert.Equal(3.5, result.Data.BikeRouteLengthKm);
        Assert.Equal(200, result.Data.NearestRouteMetres);
    }

    [Fact]
    public async Task GreenSpaceEndpoint_ReturnsExpectedData()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/v1/neighbourhoods/garneau-life/green-space");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<GreenSpaceDto>>();
        Assert.NotNull(result?.Data);
        Assert.Equal(450, result.Data.TreeCount);
        Assert.Equal(300, result.Data.TreesPerSqKm);
        Assert.True(result.Data.Limitations.Contains("City-maintained"));
    }

    [Fact]
    public async Task AccessibilityEndpoint_ReturnsExpectedData()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/v1/neighbourhoods/garneau-life/accessibility");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<AccessibilityDto>>();
        Assert.NotNull(result?.Data);
        Assert.Equal(3, result.Data.WashroomCount);
        Assert.Equal(5, result.Data.AccessibleAmenities);
    }

    [Fact]
    public async Task WinterEndpoint_ReturnsDataWhenNoSnow()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/v1/neighbourhoods/garneau-life/winter");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<WinterDto>>();
        Assert.NotNull(result?.Data);
        Assert.Equal(0, result.Data.ActiveSnowRoutes);
        Assert.Equal("No active winter operations", result.Data.StatusSummary);
    }

    [Fact]
    public async Task PetsEndpoint_ReturnsExpectedData()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/v1/neighbourhoods/garneau-life/pets");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<PetsDto>>();
        Assert.NotNull(result?.Data);
        Assert.Equal(180, result.Data.LicensedDogs);
        Assert.Equal(65, result.Data.LicensedCats);
        Assert.Equal(120, result.Data.DogsPerThousand);
        Assert.Equal(2, result.Data.OffLeashCount);
    }

    [Fact]
    public async Task SubResource_NonExistentNeighbourhood_ReturnsNotFound()
    {
        var endpoints = new[]
        {
            "/api/v1/neighbourhoods/nonexistent/recreation",
            "/api/v1/neighbourhoods/nonexistent/community",
            "/api/v1/neighbourhoods/nonexistent/pets",
        };

        var client = _factory.CreateClient();
        foreach (var url in endpoints)
        {
            var response = await client.GetAsync(url);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }
}
