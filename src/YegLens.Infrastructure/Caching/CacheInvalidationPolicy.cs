using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using YegLens.Application.Interfaces;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Caching;

public class CacheInvalidationPolicy : ICacheInvalidationPolicy
{
    private readonly IDbContextFactory<YegLensDbContext> _dbFactory;
    private readonly ILogger<CacheInvalidationPolicy> _logger;

    private static readonly string[] AllowedPrefixes =
    [
        "neighbourhood:", "map:", "data:", "data-sources:"
    ];

    private static readonly Dictionary<string, string[]> DatasetPatternMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["neighbourhoods"] = ["neighbourhood:list:*", "neighbourhood:*:detail:*", "neighbourhood:*:section:*", "map:neighbourhoods:*"],

        ["parks"] = ["map:recreation:*", "neighbourhood:*:section:recreation:*", "neighbourhood:*:section:green-space:*", "neighbourhood:*:section:overview:*"],
        ["playgrounds"] = ["map:recreation:*", "neighbourhood:*:section:family-amenities:*", "neighbourhood:*:section:overview:*"],
        ["sports_fields"] = ["map:family-amenities:*", "neighbourhood:*:section:family-amenities:*"],
        ["tennis_courts"] = ["map:family-amenities:*", "neighbourhood:*:section:family-amenities:*"],
        ["outdoor_pools"] = ["map:family-amenities:*", "neighbourhood:*:section:family-amenities:*"],
        ["spray_parks"] = ["map:family-amenities:*", "neighbourhood:*:section:family-amenities:*"],
        ["recreation_facilities"] = ["map:recreation:*", "neighbourhood:*:section:recreation:*"],
        ["community_league_halls"] = ["map:community-halls:*", "neighbourhood:*:section:community:*"],

        ["transit_stops"] = ["neighbourhood:*:section:transit:*", "neighbourhood:*:section:overview:*"],
        ["lrt_stations"] = ["neighbourhood:*:section:transit:*"],

        ["bike_routes"] = ["map:bike-routes:*", "neighbourhood:*:section:cycling:*"],

        ["city_trees"] = ["map:trees:*", "neighbourhood:*:section:green-space:*"],
        ["naturalized_areas"] = ["neighbourhood:*:section:green-space:*"],

        ["public_washrooms"] = ["map:washrooms:*", "neighbourhood:*:section:accessibility:*"],

        ["pet_licenses"] = ["neighbourhood:*:section:pets:*"],
        ["dog_breeds"] = [],
        ["off_leash_areas"] = ["map:off-leash-areas:*", "neighbourhood:*:section:pets:*"],

        ["facility_notifications"] = ["map:live-notices:*"],
        ["trail_closures"] = ["map:live-notices:*"],
        ["green_shack"] = [],
        ["snow_clearing"] = ["neighbourhood:*:section:winter:*"],

        ["libraries"] = ["neighbourhood:*:section:overview:*"],

        ["schools"] = ["neighbourhood:*:section:overview:*"],

        ["building_permits"] = ["neighbourhood:*:detail:*", "data:*"],
        ["development_permits"] = ["neighbourhood:*:detail:*", "data:*"],
        ["311_requests"] = ["neighbourhood:*:detail:*", "data:*"],
        ["traffic_disruptions"] = ["neighbourhood:*:detail:*"],
        ["current_assessments"] = ["neighbourhood:*:detail:*", "neighbourhood:*:section:overview:*", "data:*"],
        ["historical_assessments"] = ["neighbourhood:*:detail:*", "data:*"],
    };

    public CacheInvalidationPolicy(
        IDbContextFactory<YegLensDbContext> dbFactory,
        ILogger<CacheInvalidationPolicy> logger)
    {
        _dbFactory = dbFactory;
        _logger = logger;
    }

    public Task<IReadOnlyList<string>> GetPatternsForDatasetKeyAsync(
        string datasetKey,
        CancellationToken cancellationToken)
    {
        if (DatasetPatternMap.TryGetValue(datasetKey, out var patterns))
        {
            return Task.FromResult<IReadOnlyList<string>>(patterns);
        }

        _logger.LogDebug("No invalidation patterns defined for dataset key {Key}", datasetKey);
        return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
    }

    public async Task<IReadOnlyList<string>> GetPatternsForNeighbourhoodAsync(
        Guid neighbourhoodId,
        CancellationToken cancellationToken)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var slug = await db.Neighbourhoods
            .Where(n => n.Id == neighbourhoodId)
            .Select(n => n.Slug)
            .FirstOrDefaultAsync(cancellationToken);

        if (slug is null)
        {
            _logger.LogWarning("Neighbourhood {Id} not found for invalidation", neighbourhoodId);
            return Array.Empty<string>();
        }

        return new[]
        {
            $"neighbourhood:{slug}:detail:*",
            $"neighbourhood:{slug}:section:*"
        };
    }

    public string? ValidatePattern(string keyPattern)
    {
        foreach (var prefix in AllowedPrefixes)
        {
            if (keyPattern.StartsWith(prefix, StringComparison.Ordinal))
                return keyPattern;
        }

        _logger.LogWarning("Rejected untrusted cache invalidation pattern: {Pattern}", keyPattern);
        return null;
    }
}
