using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class PetLicenseImporter : BaseImporter
{
    private readonly YegLensDbContext _db;

    public PetLicenseImporter(ISocrataClient socrata, ILogger<PetLicenseImporter> logger,
        IMessageBus messageBus, YegLensDbContext db) : base(socrata, logger, messageBus) => _db = db;

    public override string DatasetKey => "pet_licenses";

    protected override bool RequiresUsableRecords => true;

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var neighbourhoods = await _db.Neighbourhoods.Where(n => n.IsResidential).ToListAsync(cancellationToken);

        await _db.NeighbourhoodPetSnapshots.ExecuteDeleteAsync(cancellationToken);

        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);
        foreach (var m in metrics)
        {
            m.LicensedDogCount = 0;
            m.LicensedCatCount = 0;
            m.LicensedDogsPerThousandProperties = 0;
            m.LicensedCatsPerThousandProperties = 0;
        }

        var fetched = 0; var inserted = 0; var updated = 0; var rejected = 0;
        var snapshotDate = DateTime.UtcNow.Date;
        var petCounts = new Dictionary<(Guid NeighbourhoodId, string PetType), int>();
        var sourceRecordCounts = new Dictionary<(Guid NeighbourhoodId, string PetType), int>();

        // Get residential property counts from latest assessment aggregates
        var latestAssessments = await _db.PropertyAssessmentAggregates
            .GroupBy(a => a.NeighbourhoodId)
            .Select(g => new { NeighbourhoodId = g.Key, MaxYear = g.Max(a => a.AssessmentYear) })
            .Join(_db.PropertyAssessmentAggregates,
                g => new { g.NeighbourhoodId, Year = g.MaxYear },
                a => new { a.NeighbourhoodId, Year = a.AssessmentYear },
                (g, a) => new { a.NeighbourhoodId, a.ResidentialPropertyCount })
            .ToDictionaryAsync(x => x.NeighbourhoodId, x => x.ResidentialPropertyCount, cancellationToken);

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 5000, cancellationToken))
        {
            var records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();
            fetched += records.Count;
            foreach (var record in records)
            {
                try
                {
                    var nbhNumber = GS(record, "neighbourhood_number") ?? GS(record, "neighbourhood_id");
                    var petType = GS(record, "pet_type") ?? GS(record, "animal_type") ?? "unknown";
                    var countStr = GS(record, "license_count") ?? GS(record, "count");
                    if (nbhNumber == null || !int.TryParse(countStr, out var count)) { rejected++; continue; }

                    var nbh = neighbourhoods.FirstOrDefault(n => n.CityNeighbourhoodId == nbhNumber);
                    if (nbh == null) continue;

                    var normalizedType = petType.ToLowerInvariant() switch
                    {
                        "dog" or "dogs" => "Dog",
                        "cat" or "cats" => "Cat",
                        _ => "Other"
                    };

                    var key = (nbh.Id, normalizedType);
                    petCounts[key] = petCounts.GetValueOrDefault(key) + count;
                    sourceRecordCounts[key] = sourceRecordCounts.GetValueOrDefault(key) + 1;

                    latestAssessments.TryGetValue(nbh.Id, out var propCount);
                    var metric = metrics.FirstOrDefault(m => m.NeighbourhoodId == nbh.Id);
                    if (metric == null) continue;

                    switch (normalizedType)
                    {
                        case "Dog":
                            metric.LicensedDogCount += count;
                            metric.LicensedDogsPerThousandProperties = propCount > 0
                                ? (double)metric.LicensedDogCount / propCount * 1000 : 0;
                            break;
                        case "Cat":
                            metric.LicensedCatCount += count;
                            metric.LicensedCatsPerThousandProperties = propCount > 0
                                ? (double)metric.LicensedCatCount / propCount * 1000 : 0;
                            break;
                    }
                }
                catch { rejected++; }
            }
        }

        foreach (var (key, count) in petCounts)
        {
            latestAssessments.TryGetValue(key.NeighbourhoodId, out var propCount);
            var snapshot = NeighbourhoodPetSnapshot.Create(
                key.NeighbourhoodId,
                snapshotDate,
                key.PetType,
                count,
                propCount,
                sourceRecordCounts.GetValueOrDefault(key));
            _db.NeighbourhoodPetSnapshots.Add(snapshot);
            inserted++;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, updated, rejected);
    }

    private static string? GS(JsonElement r, string k) => r.TryGetProperty(k, out var p) && p.ValueKind != JsonValueKind.Null ? p.GetString() : null;
}
