namespace YegLens.Application.Interfaces;

public interface ICacheInvalidationPolicy
{
    Task<IReadOnlyList<string>> GetPatternsForDatasetKeyAsync(
        string datasetKey,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> GetPatternsForNeighbourhoodAsync(
        Guid neighbourhoodId,
        CancellationToken cancellationToken);

    string? ValidatePattern(string keyPattern);
}
