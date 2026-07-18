namespace YegLens.Contracts;

public record ApiResponse<T>(
    T Data,
    ResponseMetadata Metadata);

public record ResponseMetadata(
    DateTime GeneratedAtUtc,
    List<SourceInfoDto> Sources);

public record SourceInfoDto(
    string Name,
    string DatasetId,
    DateTime SourceUpdatedUtc,
    DateTime ImportedUtc);

public record DataSourceDto(
    string Key,
    string DisplayName,
    string DatasetId,
    string Category,
    string SourceUrl,
    string Status,
    DateTime? LastSourceUpdatedUtc,
    DateTime? LastSuccessfulImportUtc,
    int? ImportedRecordCount);
