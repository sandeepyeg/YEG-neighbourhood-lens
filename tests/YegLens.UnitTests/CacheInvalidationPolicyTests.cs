using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Caching;
using YegLens.Infrastructure.Persistence;

namespace YegLens.UnitTests;

public class CacheInvalidationPolicyTests
{
    private static IDbContextFactory<YegLensDbContext> CreateInMemoryDbFactory()
    {
        var options = new DbContextOptionsBuilder<YegLensDbContext>()
            .UseInMemoryDatabase($"TestDb_{Guid.NewGuid()}")
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var context = new YegLensDbContext(options);
        return new StaticDbContextFactory(context);
    }

    private sealed class StaticDbContextFactory : IDbContextFactory<YegLensDbContext>
    {
        private readonly YegLensDbContext _context;
        public StaticDbContextFactory(YegLensDbContext context) => _context = context;
        public YegLensDbContext CreateDbContext() => _context;
        public ValueTask<YegLensDbContext> CreateDbContextAsync(CancellationToken ct = default)
            => ValueTask.FromResult(_context);
    }

    [Fact]
    public async Task GetPatternsForDatasetKey_KnownKey_ReturnsExpectedPatterns()
    {
        var dbFactory = CreateInMemoryDbFactory();
        var policy = new CacheInvalidationPolicy(dbFactory, NullLogger<CacheInvalidationPolicy>.Instance);

        var patterns = await policy.GetPatternsForDatasetKeyAsync("bike_routes", CancellationToken.None);

        Assert.Contains("map:bike-routes:*", patterns);
        Assert.Contains("neighbourhood:*:section:cycling:*", patterns);
    }

    [Fact]
    public async Task GetPatternsForDatasetKey_UnknownKey_ReturnsEmptyList()
    {
        var dbFactory = CreateInMemoryDbFactory();
        var policy = new CacheInvalidationPolicy(dbFactory, NullLogger<CacheInvalidationPolicy>.Instance);

        var patterns = await policy.GetPatternsForDatasetKeyAsync("nonexistent_key", CancellationToken.None);

        Assert.Empty(patterns);
    }

    [Fact]
    public async Task GetPatternsForNeighbourhood_ExistingNeighbourhood_ReturnsDetailAndSectionPatterns()
    {
        var dbFactory = CreateInMemoryDbFactory();
        await using var db = dbFactory.CreateDbContext();

        var nbh = Neighbourhood.Create(
            "2010", "Garneau", "garneau", "desc", "description",
            "Residential", true, "Ward 8", "District 4",
            null!, 1.5, 53.5, -113.5, "65fr-66s6");
        db.Neighbourhoods.Add(nbh);
        await db.SaveChangesAsync();

        var policy = new CacheInvalidationPolicy(dbFactory, NullLogger<CacheInvalidationPolicy>.Instance);
        var patterns = await policy.GetPatternsForNeighbourhoodAsync(nbh.Id, CancellationToken.None);

        Assert.Contains("neighbourhood:garneau:detail:*", patterns);
        Assert.Contains("neighbourhood:garneau:section:*", patterns);
    }

    [Fact]
    public async Task GetPatternsForNeighbourhood_NonExistent_ReturnsEmptyList()
    {
        var dbFactory = CreateInMemoryDbFactory();
        var policy = new CacheInvalidationPolicy(dbFactory, NullLogger<CacheInvalidationPolicy>.Instance);

        var patterns = await policy.GetPatternsForNeighbourhoodAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Empty(patterns);
    }

    [Theory]
    [InlineData("neighbourhood:garneau:*", true)]
    [InlineData("map:recreation:*", true)]
    [InlineData("data:freshness:*", true)]
    [InlineData("data-sources:*", true)]
    [InlineData("evil:drop-all", false)]
    [InlineData("*", false)]
    public void ValidatePattern_RejectsUntrustedPrefixes(string pattern, bool expectedValid)
    {
        var dbFactory = CreateInMemoryDbFactory();
        var policy = new CacheInvalidationPolicy(dbFactory, NullLogger<CacheInvalidationPolicy>.Instance);

        var result = policy.ValidatePattern(pattern);

        if (expectedValid)
            Assert.NotNull(result);
        else
            Assert.Null(result);
    }

    [Fact]
    public async Task GetPatternsForDatasetKey_ImportCompleted_MultiplePatterns()
    {
        var dbFactory = CreateInMemoryDbFactory();
        var policy = new CacheInvalidationPolicy(dbFactory, NullLogger<CacheInvalidationPolicy>.Instance);

        var patterns = await policy.GetPatternsForDatasetKeyAsync("neighbourhoods", CancellationToken.None);

        Assert.Contains("neighbourhood:list:*", patterns);
        Assert.Contains("map:neighbourhoods:*", patterns);
    }
}
