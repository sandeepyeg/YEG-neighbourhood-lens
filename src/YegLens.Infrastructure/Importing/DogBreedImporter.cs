using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class DogBreedImporter : BaseImporter
{
    private readonly YegLensDbContext _db;

    public DogBreedImporter(ISocrataClient socrata, ILogger<DogBreedImporter> logger,
        IMessageBus messageBus, YegLensDbContext db) : base(socrata, logger, messageBus) => _db = db;

    public override string DatasetKey => "dog_breeds";

    protected override bool RequiresUsableRecords => true;

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var existing = await _db.DogBreedSnapshots.ToListAsync(cancellationToken);
        foreach (var b in existing) _db.DogBreedSnapshots.Remove(b);

        var fetched = 0; var inserted = 0; var updated = 0; var rejected = 0;
        var snapshotDate = DateTime.UtcNow.Date;

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 5000, cancellationToken))
        {
            var records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();
            fetched += records.Count;
            foreach (var record in records)
            {
                try
                {
                    var breedName = GS(record, "breed") ?? GS(record, "breed_name") ?? GS(record, "primary_breed");
                    var countStr = GS(record, "count") ?? GS(record, "license_count");
                    if (breedName == null || !int.TryParse(countStr, out var count)) { rejected++; continue; }

                    _db.DogBreedSnapshots.Add(DogBreedSnapshot.Create(
                        snapshotDate, breedName, count,
                        geographicLevel: "City", geographicValue: "Edmonton"));
                    inserted++;
                }
                catch { rejected++; }
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, updated, rejected);
    }

    private static string? GS(JsonElement r, string k) => r.TryGetProperty(k, out var p) && p.ValueKind != JsonValueKind.Null ? p.GetString() : null;
}
