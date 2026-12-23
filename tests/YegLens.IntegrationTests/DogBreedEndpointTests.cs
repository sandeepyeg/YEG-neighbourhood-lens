using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using YegLens.Contracts;
using YegLens.Contracts.Neighbourhoods;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.IntegrationTests;

[Collection("InMemoryTests")]
public class DogBreedEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public DogBreedEndpointTests(WebApplicationFactory<Program> factory)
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

                var snapshotDate = new DateTime(2026, 12, 22);
                db.DogBreedSnapshots.Add(DogBreedSnapshot.Create(snapshotDate, "BEAGLE", 500));
                db.DogBreedSnapshots.Add(DogBreedSnapshot.Create(snapshotDate, "SHIH TZU", 6634));
                db.SaveChanges();
            });
        });
    }

    [Fact]
    public async Task GetDogBreeds_ReturnsSnapshotsSortedByLicensedCountWithSourceMetadata()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/v1/pets/dog-breeds");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<YegLens.Contracts.ApiResponse<List<DogBreedDto>>>();
        Assert.NotNull(payload?.Data);
        Assert.Collection(payload.Data,
            first =>
            {
                Assert.Equal("SHIH TZU", first.BreedName);
                Assert.Equal(6634, first.LicensedCount);
                Assert.Equal(new DateTime(2026, 12, 22), first.SnapshotDate);
            },
            second =>
            {
                Assert.Equal("BEAGLE", second.BreedName);
                Assert.Equal(500, second.LicensedCount);
            });
        var source = Assert.Single(payload.Metadata.Sources);
        Assert.Equal("Dog Breed Count", source.Name);
        Assert.Equal("b7xu-k2x2", source.DatasetId);
    }
}
