namespace YegLens.Domain.Entities;

public class DataSource
{
    public Guid Id { get; private set; }
    public string Key { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    public string SocrataDatasetId { get; private set; } = null!;
    public string Category { get; private set; } = null!;
    public string SourceUrl { get; private set; } = null!;
    public string? ExpectedGeometryType { get; private set; }
    public string? ExpectedUpdateFrequency { get; private set; }
    public bool Enabled { get; private set; }
    public DataSourceStatus Status { get; private set; }
    public DateTime? LastMetadataCheckUtc { get; private set; }
    public DateTime? LastSuccessfulImportUtc { get; private set; }
    public DateTime? LastAttemptUtc { get; private set; }
    public DateTime? LastSourceModifiedUtc { get; private set; }
    public int? ImportedRecordCount { get; private set; }
    public string? FailureMessage { get; private set; }
    public string? SchemaFingerprint { get; private set; }
    public DateTime CreatedUtc { get; private set; }
    public DateTime UpdatedUtc { get; private set; }

    private DataSource() { }

    public static DataSource Create(
        string key,
        string displayName,
        string socrataDatasetId,
        string category,
        string? expectedGeometryType = null,
        string? expectedUpdateFrequency = null)
    {
        var utcNow = DateTime.UtcNow;
        return new DataSource
        {
            Id = Guid.CreateVersion7(),
            Key = key,
            DisplayName = displayName,
            SocrataDatasetId = socrataDatasetId,
            Category = category,
            SourceUrl = $"https://data.edmonton.ca/d/{socrataDatasetId}",
            ExpectedGeometryType = expectedGeometryType,
            ExpectedUpdateFrequency = expectedUpdateFrequency,
            Enabled = true,
            Status = DataSourceStatus.Pending,
            CreatedUtc = utcNow,
            UpdatedUtc = utcNow
        };
    }

    public void MarkImportStarted()
    {
        LastAttemptUtc = DateTime.UtcNow;
        Status = DataSourceStatus.Importing;
        UpdatedUtc = DateTime.UtcNow;
    }

    public void MarkImportSucceeded(int recordCount, DateTime? sourceModified, string? schemaFingerprint)
    {
        LastSuccessfulImportUtc = DateTime.UtcNow;
        LastSourceModifiedUtc = sourceModified;
        ImportedRecordCount = recordCount;
        SchemaFingerprint = schemaFingerprint;
        Status = DataSourceStatus.Active;
        FailureMessage = null;
        UpdatedUtc = DateTime.UtcNow;
    }

    public void MarkImportFailed(string reason)
    {
        Status = LastSuccessfulImportUtc.HasValue
            ? DataSourceStatus.Active
            : DataSourceStatus.Error;
        FailureMessage = reason;
        LastAttemptUtc = DateTime.UtcNow;
        UpdatedUtc = DateTime.UtcNow;
    }

    public void MarkMetadataChecked(string? schemaFingerprint)
    {
        LastMetadataCheckUtc = DateTime.UtcNow;
        if (schemaFingerprint != null)
            SchemaFingerprint = schemaFingerprint;
        UpdatedUtc = DateTime.UtcNow;
    }

    public void Disable(string reason)
    {
        Enabled = false;
        Status = DataSourceStatus.Disabled;
        FailureMessage = reason;
        UpdatedUtc = DateTime.UtcNow;
    }

    public bool SyncDefinitionFrom(DataSource definition)
    {
        var changed = false;
        if (DisplayName != definition.DisplayName) { DisplayName = definition.DisplayName; changed = true; }
        if (SocrataDatasetId != definition.SocrataDatasetId)
        {
            SocrataDatasetId = definition.SocrataDatasetId;
            SourceUrl = definition.SourceUrl;
            SchemaFingerprint = null;
            LastSuccessfulImportUtc = null;
            LastSourceModifiedUtc = null;
            changed = true;
        }
        if (Category != definition.Category) { Category = definition.Category; changed = true; }
        if (ExpectedGeometryType != definition.ExpectedGeometryType) { ExpectedGeometryType = definition.ExpectedGeometryType; changed = true; }
        if (ExpectedUpdateFrequency != definition.ExpectedUpdateFrequency) { ExpectedUpdateFrequency = definition.ExpectedUpdateFrequency; changed = true; }

        if (!Enabled)
        {
            Enabled = true;
            Status = DataSourceStatus.Pending;
            FailureMessage = null;
            changed = true;
        }

        if (changed)
            UpdatedUtc = DateTime.UtcNow;

        return changed;
    }
}

public enum DataSourceStatus
{
    Pending = 0,
    Importing = 1,
    Active = 2,
    Error = 3,
    Disabled = 4
}
