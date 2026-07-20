namespace YegLens.Application.Interfaces;

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);
    Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default);
    Task InvalidateAsync(string keyPattern, CancellationToken cancellationToken = default);
}

public static class CacheKeys
{
    public static string NeighbourhoodList() => "neighbourhood:list:v1";
    public static string NeighbourhoodListPattern() => "neighbourhood:list:*";

    public static string NeighbourhoodSearch(string query) =>
        $"neighbourhood:search:{query.ToLowerInvariant().Trim()}:v1";
    public static string NeighbourhoodSearchPattern() => "neighbourhood:search:*";

    public static string NeighbourhoodDetail(string slug) => $"neighbourhood:{slug}:detail:v1";
    public static string NeighbourhoodDetailPattern(string slug) => $"neighbourhood:{slug}:detail:*";
    public static string NeighbourhoodSection(string slug, string section) =>
        $"neighbourhood:{slug}:section:{section}:v1";
    public static string NeighbourhoodSectionPattern(string slug) => $"neighbourhood:{slug}:section:*";

    public static string MapNeighbourhoods() => "map:neighbourhoods:v1";
    public static string MapLayer(string layer, string? bboxKey = null) =>
        bboxKey != null ? $"map:{layer}:bbox:{bboxKey}:v1" : $"map:{layer}:all:v1";
    public static string MapLayerPattern(string layer) => $"map:{layer}:*";

    public static string DataSourcesList() => "data-sources:list:v1";
    public static string DataFreshness() => "data:freshness:v1";
    public static string DataSourcesPattern() => "data-sources:*";
    public static string DataPattern() => "data:*";

    public static string NormalizeBbox(double minLng, double minLat, double maxLng, double maxLat) =>
        $"{Math.Round(minLng, 4)}:{Math.Round(minLat, 4)}:{Math.Round(maxLng, 4)}:{Math.Round(maxLat, 4)}";
}
