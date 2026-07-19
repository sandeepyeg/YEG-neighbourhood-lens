using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using YegLens.Contracts.Neighbourhoods;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.IntegrationTests;

[Collection("InMemoryTests")]
public class ContractTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ContractTests(WebApplicationFactory<Program> factory)
    {
        Environment.SetEnvironmentVariable("UseInMemoryDatabase", "true");
        Environment.SetEnvironmentVariable("Redis:ConnectionString", "localhost:6379,abortConnect=false");

        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // Seed some data for the test endpoints to return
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
            "2010",
            "Garneau",
            "garneau",
            "Garneau Descriptive",
            "Garneau Description",
            "Residential",
            true,
            "Ward 8",
            "District 4",
            null!, // Geometry can be null in memory
            1.5,
            53.523,
            -113.521,
            "65fr-66s6"
        );

        db.Neighbourhoods.Add(nbh);

        var metrics = NeighbourhoodCurrentMetric.Create(nbh.Id);
        metrics.ParksCount = 5;
        metrics.PlaygroundsCount = 2;
        metrics.TransitStopsPerSqKm = 12.4;
        db.NeighbourhoodCurrentMetrics.Add(metrics);

        var percentile = NeighbourhoodPercentile.Create(nbh.Id);
        percentile.ParksPercentile = 0.8;
        percentile.PlaygroundsPercentile = 0.6;
        percentile.TransitStopsPerSqKmPercentile = 0.7;
        db.NeighbourhoodPercentiles.Add(percentile);

        var assessment = PropertyAssessmentAggregate.Create(
            nbh.Id,
            2026,
            1200,
            450000m,
            380000m,
            550000m,
            1975,
            65.2,
            40.0,
            10.0,
            50.0,
            1200
        );
        db.PropertyAssessmentAggregates.Add(assessment);

        var summary = NeighbourhoodSummary.CreateDeterministic(
            nbh.Id,
            1,
            "Garneau overview",
            "Strengths",
            "Tradeoffs",
            "Recent changes",
            "Verification items",
            "Data limitations"
        );
        db.NeighbourhoodSummaries.Add(summary);

        db.SaveChanges();
    }

    [Fact]
    public async Task GetNeighbourhoods_ReturnsSuccessAndValidSchema()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/v1/neighbourhoods");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<List<NeighbourhoodListItem>>>();
        Assert.NotNull(apiResponse);
        Assert.NotNull(apiResponse.Data);
        Assert.NotEmpty(apiResponse.Data);

        var item = apiResponse.Data.FirstOrDefault(n => n.Slug == "garneau");
        Assert.NotNull(item);
        Assert.Equal("Garneau", item!.Name);
        Assert.Equal("Ward 8", item.Ward);
    }

    [Fact]
    public async Task GetNeighbourhoodDetail_ReturnsSuccessAndValidDetails()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/v1/neighbourhoods/garneau");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<NeighbourhoodDetail>>();
        Assert.NotNull(apiResponse);
        Assert.NotNull(apiResponse.Data);

        var detail = apiResponse.Data;
        Assert.Equal("Garneau", detail.Name);
        Assert.Equal(450000m, detail.Housing.MedianAssessedValue);
        Assert.Equal(5, detail.Amenities.Parks);
        Assert.Equal(2, detail.Amenities.Playgrounds);
    }

    [Fact]
    public async Task GetNeighbourhoodDetail_NonExistent_ReturnsNotFound()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/v1/neighbourhoods/nonexistent");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

public record ApiResponse<T>(T Data, object Metadata);
