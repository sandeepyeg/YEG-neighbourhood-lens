using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class PlaygroundImporter : BaseImporter
{
    private readonly YegLensDbContext _db;

    public PlaygroundImporter(ISocrataClient socrata, ILogger<PlaygroundImporter> logger,
        IMessageBus messageBus, YegLensDbContext db)
        : base(socrata, logger, messageBus)
    {
        _db = db;
    }

    public override string DatasetKey => "playgrounds";

    protected override bool RequiresUsableRecords => true;

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var neighbourhoods = await _db.Neighbourhoods.Where(n => n.IsResidential).ToListAsync(cancellationToken);
        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);
        foreach (var m in metrics) { m.PlaygroundsCount = 0; m.AccessiblePlaygroundsCount = 0; }

        var fetched = 0;
        var updated = 0;
        var rejected = 0;

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 5000, cancellationToken))
        {
            var records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();
            fetched += records.Count;
            foreach (var record in records)
            {
                try
                {
                    var nbhId = record.TryGetProperty("neighbourhood_id", out var n) ? n.GetString() : null;
                    if (nbhId == null) { rejected++; continue; }
                    var accessibility = record.TryGetProperty("accessibility", out var a) ? a.GetString() : null;
                    var isAccessible = accessibility != null &&
                        accessibility.Contains("accessible", StringComparison.OrdinalIgnoreCase) &&
                        !accessibility.Equals("Unknown", StringComparison.OrdinalIgnoreCase);
                    var nbh = neighbourhoods.FirstOrDefault(x => x.CityNeighbourhoodId == nbhId);
                    if (nbh == null) continue;
                    var m = metrics.FirstOrDefault(x => x.NeighbourhoodId == nbh.Id);
                    if (m == null) continue;
                    m.PlaygroundsCount++;
                    if (isAccessible) m.AccessiblePlaygroundsCount++;
                    updated++;
                }
                catch { rejected++; }
            }
        }
        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, 0, updated, rejected);
    }
}
