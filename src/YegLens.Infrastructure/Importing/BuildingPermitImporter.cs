using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class BuildingPermitImporter : BaseImporter
{
    private readonly YegLensDbContext _db;

    public BuildingPermitImporter(
        ISocrataClient socrata,
        ILogger<BuildingPermitImporter> logger,
        IMessageBus messageBus,
        YegLensDbContext db)
        : base(socrata, logger, messageBus)
    {
        _db = db;
    }

    public override string DatasetKey => "building_permits";

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var cutOffDate = DateTime.UtcNow.AddMonths(-12);

        // Reset building permit counts for all neighbourhoods
        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);
        foreach (var m in metrics) m.BuildingPermits12Months = 0;

        var fetched = 0;
        var rejected = 0;
        var neighbourhoodPermitCounts = new Dictionary<Guid, int>();

        var neighbourhoods = await _db.Neighbourhoods
            .Where(n => n.IsResidential)
            .ToDictionaryAsync(n => n.CityNeighbourhoodId, n => n.Id, cancellationToken);

        var env = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production";
        var isDev = env.Equals("Development", StringComparison.OrdinalIgnoreCase);
        var pageCount = 0;

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 5000, cancellationToken))
        {
            pageCount++;
            if (isDev && pageCount > 10) break;

            var records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();
            fetched += records.Count;

            foreach (var record in records)
            {
                try
                {
                    var issueDateStr = record.TryGetProperty("issue_date", out var d)
                        ? d.GetString() : null;
                    if (issueDateStr == null) { rejected++; continue; }

                    var issueDate = DateTime.Parse(issueDateStr);
                    if (issueDate < cutOffDate) continue;

                    var nbhNumber = record.TryGetProperty("neighbourhood_numberr", out var nn)
                        ? nn.GetString() : null;
                    if (nbhNumber == null) { rejected++; continue; }

                    if (!neighbourhoods.TryGetValue(nbhNumber, out var nbhId)) continue;

                    if (!neighbourhoodPermitCounts.ContainsKey(nbhId))
                        neighbourhoodPermitCounts[nbhId] = 0;
                    neighbourhoodPermitCounts[nbhId]++;
                }
                catch { rejected++; }
            }
        }

        foreach (var (nbhId, count) in neighbourhoodPermitCounts)
        {
            var metric = metrics.FirstOrDefault(m => m.NeighbourhoodId == nbhId);
            if (metric != null)
                metric.BuildingPermits12Months = count;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, 0, metrics.Count, rejected);
    }
}
