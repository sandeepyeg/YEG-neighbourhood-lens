namespace YegLens.Application.Interfaces;

public interface ISocrataClient
{
    Task<SocrataMetadata> GetMetadataAsync(string datasetId, CancellationToken cancellationToken);
    IAsyncEnumerable<string> GetRowsAsync(string datasetId, int pageSize = 1000, CancellationToken cancellationToken = default, string? query = null);
    Task<string> GetGeoJsonAsync(string datasetId, CancellationToken cancellationToken);
}

public record SocrataMetadata(
    string Id,
    string Name,
    long RowsUpdatedAt,
    IReadOnlyList<SocrataColumn> Columns);

public record SocrataColumn(
    string Name,
    string DisplayName,
    string DataType);
