using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class DogBreedImporter : BaseImporter
{
    private const int MaxBreedNameLength = 200;

    private static readonly string[] BreedColumns = ["breed", "breed_name", "primary_breed"];
    private static readonly string[] CountColumns = ["count_o_objectid", "count", "license_count"];

    private readonly YegLensDbContext _db;

    public DogBreedImporter(ISocrataClient socrata, ILogger<DogBreedImporter> logger,
        IMessageBus messageBus, YegLensDbContext db) : base(socrata, logger, messageBus) => _db = db;

    public override string DatasetKey => "dog_breeds";

    protected override bool RequiresUsableRecords => true;

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        ValidateMapping(metadata);

        var parsed = new List<(string BreedName, int Count)>();
        var seenBreeds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var fetched = 0;
        var rejected = 0;

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 5000, cancellationToken))
        {
            List<JsonElement> records;
            try
            {
                records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException("Dog breed import received malformed JSON rows", ex);
            }

            fetched += records.Count;
            foreach (var record in records)
            {
                if (record.ValueKind != JsonValueKind.Object ||
                    !TryReadBreedName(record, out var breedName) ||
                    !TryReadCount(record, out var count))
                {
                    rejected++;
                    continue;
                }

                // Source rows are already aggregated by breed. Do not sum duplicates;
                // keep the first occurrence and reject later rows for the same breed.
                if (!seenBreeds.Add(breedName))
                {
                    rejected++;
                    continue;
                }

                parsed.Add((breedName, count));
            }
        }

        // Validate everything before replacing the snapshot. If the source is empty or
        // all rows are invalid, BaseImporter rejects the import and the last good
        // snapshot is never touched.
        if (parsed.Count == 0)
            return (fetched, 0, 0, rejected);

        var snapshotDate = DateTime.UtcNow.Date;
        var existing = await _db.DogBreedSnapshots.ToListAsync(cancellationToken);
        if (existing.Count > 0)
        {
            _db.DogBreedSnapshots.RemoveRange(existing);
            // Persist the delete inside the import transaction before inserting the same
            // date/breed keys, so a same-day re-import cannot hit the unique index. The
            // orchestrator rolls the transaction back if any later step fails.
            await _db.SaveChangesAsync(cancellationToken);
        }

        foreach (var (breedName, count) in parsed)
        {
            _db.DogBreedSnapshots.Add(DogBreedSnapshot.Create(
                snapshotDate, breedName, count,
                geographicLevel: "City", geographicValue: "Edmonton"));
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, parsed.Count, 0, rejected);
    }

    private static void ValidateMapping(SocrataMetadata metadata)
    {
        var columns = metadata.Columns.Select(c => c.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!BreedColumns.Any(columns.Contains))
        {
            throw new InvalidOperationException(
                $"Dog breed dataset metadata is missing a breed name column " +
                $"(expected one of: {string.Join(", ", BreedColumns)}). " +
                $"Available: {string.Join(", ", metadata.Columns.Select(c => c.Name))}");
        }

        if (!CountColumns.Any(columns.Contains))
        {
            throw new InvalidOperationException(
                $"Dog breed dataset metadata is missing a count column " +
                $"(expected one of: {string.Join(", ", CountColumns)}). " +
                $"Available: {string.Join(", ", metadata.Columns.Select(c => c.Name))}");
        }
    }

    private static bool TryReadBreedName(JsonElement record, out string breedName)
    {
        breedName = string.Empty;
        foreach (var column in BreedColumns)
        {
            if (!record.TryGetProperty(column, out var property))
                continue;

            if (property.ValueKind != JsonValueKind.String)
                return false;

            var value = property.GetString()?.Trim();
            if (string.IsNullOrWhiteSpace(value) || value.Length > MaxBreedNameLength)
                return false;

            breedName = value;
            return true;
        }

        return false;
    }

    private static bool TryReadCount(JsonElement record, out int count)
    {
        count = 0;
        foreach (var column in CountColumns)
        {
            if (!record.TryGetProperty(column, out var property))
                continue;

            return TryParseIntegralCount(property, out count);
        }

        return false;
    }

    private static bool TryParseIntegralCount(JsonElement value, out int count)
    {
        count = 0;
        decimal parsed;

        if (value.ValueKind == JsonValueKind.String)
        {
            var text = value.GetString();
            if (string.IsNullOrWhiteSpace(text))
                return false;

            // Invariant, integral decimal strings only ("6634.00", "6634").
            // No thousands separators, exponents or surrounding whitespace.
            if (!decimal.TryParse(
                    text,
                    NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture,
                    out parsed))
            {
                return false;
            }
        }
        else if (value.ValueKind == JsonValueKind.Number)
        {
            if (!value.TryGetDecimal(out parsed))
                return false;
        }
        else
        {
            return false;
        }

        if (parsed < 0 || parsed > int.MaxValue || parsed != decimal.Truncate(parsed))
            return false;

        count = (int)parsed;
        return true;
    }
}
