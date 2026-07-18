namespace YegLens.Application.Interfaces;

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);
    Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default);
    Task InvalidateAsync(string keyPattern, CancellationToken cancellationToken = default);
}

public static class CacheKeys
{
    public static string NeighbourhoodOverview(Guid neighbourhoodId, int version) =>
        $"neighbourhood:{neighbourhoodId}:overview:v{version}";

    public static string NeighbourhoodSearch(string query) =>
        $"neighbourhood:search:{query.ToLowerInvariant()}";

    public static string CurrentMetrics(Guid neighbourhoodId) =>
        $"neighbourhood:{neighbourhoodId}:metrics:current";

    public static string Percentiles(Guid neighbourhoodId) =>
        $"neighbourhood:{neighbourhoodId}:percentiles";

    public static string Summary(Guid neighbourhoodId, int version) =>
        $"neighbourhood:{neighbourhoodId}:summary:v{version}";

    public static string MapGeometry(string bbox) =>
        $"map:geometry:{bbox}";

    public static string DataFreshness =>
        "data:freshness";
}
