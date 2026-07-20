namespace YegLens.Domain.Events;

public record DatasetImportCompleted(Guid DataSourceId, string DatasetKey, int RecordCount);
public record DatasetImportFailed(Guid DataSourceId, string DatasetKey, string Reason);
public record NeighbourhoodMetricsChanged(Guid NeighbourhoodId, int NewVersion);
public record NeighbourhoodSummaryRequested(Guid NeighbourhoodId, int MetricsVersion);
public record CacheInvalidationRequested(string KeyPattern, DateTime RequestedUtc);

public record ImportDatasetRequested(
    string DatasetKey,
    Guid RequestedBy,
    DateTime RequestedUtc,
    Guid CorrelationId);

public record ImportAllDatasetsRequested(
    Guid RequestedBy,
    DateTime RequestedUtc,
    Guid CorrelationId);

public record AggregationRebuildRequested(
    bool GenerateSummaries,
    DateTime RequestedUtc,
    Guid CorrelationId);
