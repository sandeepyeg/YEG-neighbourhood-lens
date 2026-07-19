using Microsoft.Extensions.Logging;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Domain.Events;
using YegLens.Infrastructure.Socrata;

namespace YegLens.Infrastructure.Importing;

public abstract class BaseImporter
{
    protected readonly ISocrataClient Socrata;
    protected readonly ILogger Logger;
    protected readonly IMessageBus MessageBus;

    protected BaseImporter(ISocrataClient socrata, ILogger logger, IMessageBus messageBus)
    {
        Socrata = socrata;
        Logger = logger;
        MessageBus = messageBus;
    }

    public abstract string DatasetKey { get; }

    protected virtual bool RequiresUsableRecords => false;

    public async Task<ImportResult> ImportAsync(DataSource dataSource, CancellationToken cancellationToken)
    {
        var batch = ImportBatch.Start(dataSource.Id, dataSource.SchemaFingerprint);
        dataSource.MarkImportStarted();

        try
        {
            Logger.LogInformation("Starting import for {Key}", DatasetKey);

            var metadata = await Socrata.GetMetadataAsync(dataSource.SocrataDatasetId, cancellationToken);
            var schemaFingerprint = ComputeSchemaFingerprint(metadata.Columns);

            if (dataSource.SchemaFingerprint != null && dataSource.SchemaFingerprint != schemaFingerprint)
            {
                Logger.LogWarning("Schema change detected for {Key}. Old: {Old}, New: {New}",
                    DatasetKey, dataSource.SchemaFingerprint, schemaFingerprint);
            }

            var (fetched, inserted, updated, rejected) = await ImportDataAsync(metadata, batch, cancellationToken);
            if (RequiresUsableRecords && fetched == 0)
            {
                throw new InvalidOperationException(
                    $"{DatasetKey} import returned no source rows; keeping existing data");
            }

            if (RequiresUsableRecords && inserted + updated == 0 && fetched + rejected > 0)
            {
                throw new InvalidOperationException(
                    $"{DatasetKey} import did not produce any usable records from {fetched + rejected} fetched rows");
            }

            var sourceModified = TimestampParser.ParseUnixTimestamp(metadata.RowsUpdatedAt, DatasetKey, Logger);

            batch.SetProgress(fetched, inserted, updated, rejected, null);
            batch.Complete();
            dataSource.MarkImportSucceeded(inserted + updated, sourceModified?.UtcDateTime, schemaFingerprint);

            await MessageBus.PublishAsync(
                new DatasetImportCompleted(dataSource.Id, inserted + updated),
                cancellationToken);

            Logger.LogInformation("Import complete for {Key}: {Inserted} inserted, {Updated} updated, {Rejected} rejected",
                DatasetKey, inserted, updated, rejected);

            return ImportResult.Success(inserted, updated, rejected);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Import failed for {Key}", DatasetKey);
            batch.Fail(ex.Message);
            dataSource.MarkImportFailed(ex.Message);

            await MessageBus.PublishAsync(
                new DatasetImportFailed(dataSource.Id, ex.Message),
                cancellationToken);

            return ImportResult.Failure(ex.Message);
        }
    }

    protected abstract Task<(int fetched, int inserted, int updated, int rejected)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken);

    protected virtual bool ValidateColumns(SocrataMetadata metadata, params string[] required)
    {
        var existing = metadata.Columns.Select(c => c.Name).ToHashSet();
        var missing = required.Where(r => !existing.Contains(r)).ToList();

        if (missing.Count > 0)
            throw new InvalidOperationException(
                $"Missing required columns for {DatasetKey}: {string.Join(", ", missing)}. " +
                $"Available: {string.Join(", ", existing)}");

        return true;
    }

    private static string ComputeSchemaFingerprint(IReadOnlyList<SocrataColumn> columns)
    {
        var key = string.Join(",", columns.Select(c => $"{c.Name}:{c.DataType}"));
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(key))).ToLowerInvariant();
    }
}

public record ImportResult(bool IsSuccess, int Inserted, int Updated, int Rejected, string? ErrorMessage)
{
    public static ImportResult Success(int inserted, int updated, int rejected)
        => new(true, inserted, updated, rejected, null);

    public static ImportResult Failure(string error)
        => new(false, 0, 0, 0, error);
}
