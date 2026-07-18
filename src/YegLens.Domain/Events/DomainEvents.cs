using YegLens.Domain.Entities;

namespace YegLens.Domain.Events;

public record DatasetImportCompleted(Guid DataSourceId, int RecordCount);
public record DatasetImportFailed(Guid DataSourceId, string Reason);
public record NeighbourhoodMetricsChanged(Guid NeighbourhoodId, int NewVersion);
public record NeighbourhoodSummaryRequested(Guid NeighbourhoodId, int MetricsVersion);
public record CacheInvalidationRequested(string KeyPattern, DateTime RequestedUtc);
