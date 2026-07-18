namespace YegLens.Domain.Entities;

public class ImportBatch
{
    public Guid Id { get; private set; }
    public Guid DataSourceId { get; private set; }
    public DateTime StartedUtc { get; private set; }
    public DateTime? CompletedUtc { get; private set; }
    public ImportBatchStatus Status { get; private set; }
    public int FetchedCount { get; private set; }
    public int InsertedCount { get; private set; }
    public int UpdatedCount { get; private set; }
    public int RejectedCount { get; private set; }
    public string? Checkpoint { get; private set; }
    public string? SchemaFingerprint { get; private set; }
    public string? ErrorMessage { get; private set; }
    public DateTime CreatedUtc { get; private set; }

    private ImportBatch() { }

    public static ImportBatch Start(Guid dataSourceId, string? schemaFingerprint)
    {
        var utcNow = DateTime.UtcNow;
        return new ImportBatch
        {
            Id = Guid.CreateVersion7(),
            DataSourceId = dataSourceId,
            StartedUtc = utcNow,
            Status = ImportBatchStatus.Running,
            SchemaFingerprint = schemaFingerprint,
            CreatedUtc = utcNow
        };
    }

    public void SetProgress(int fetched, int inserted, int updated, int rejected, string? checkpoint)
    {
        FetchedCount = fetched;
        InsertedCount = inserted;
        UpdatedCount = updated;
        RejectedCount = rejected;
        Checkpoint = checkpoint;
    }

    public void Complete()
    {
        Status = ImportBatchStatus.Completed;
        CompletedUtc = DateTime.UtcNow;
    }

    public void Fail(string reason)
    {
        Status = ImportBatchStatus.Failed;
        ErrorMessage = reason;
        CompletedUtc = DateTime.UtcNow;
    }
}

public enum ImportBatchStatus
{
    Running = 0,
    Completed = 1,
    Failed = 2
}
