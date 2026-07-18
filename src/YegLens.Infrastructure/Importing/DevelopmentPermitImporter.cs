using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class DevelopmentPermitImporter : BaseImporter
{
    private readonly YegLensDbContext _db;

    public DevelopmentPermitImporter(
        ISocrataClient socrata,
        ILogger<DevelopmentPermitImporter> logger,
        IMessageBus messageBus,
        YegLensDbContext db)
        : base(socrata, logger, messageBus)
    {
        _db = db;
    }

    public override string DatasetKey => "development_permits";

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var cutOffDate = DateTime.UtcNow.AddMonths(-12);

        // Reset development permit counts for all neighbourhoods
        var metrics = await _db.NeighbourhoodCurrentMetrics.ToListAsync(cancellationToken);
        foreach (var m in metrics) m.DevelopmentPermits12Months = 0;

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
                    var permitDateStr = record.TryGetProperty("permit_date", out var d)
                        ? d.GetString() : null;
                    if (permitDateStr == null) { rejected++; continue; }

                    var permitDate = DateTime.Parse(permitDateStr);
                    if (permitDate < cutOffDate) continue;

                    var nbhNumber = record.TryGetProperty("neighbourhood_id", out var nn)
                        ? nn.GetString() : null;
                    if (nbhNumber == null || !neighbourhoods.TryGetValue(nbhNumber, out var neighbourhoodGuid)) 
                    { 
                        rejected++; 
                        continue; 
                    }

                    if (!neighbourhoodPermitCounts.ContainsKey(neighbourhoodGuid))
                        neighbourhoodPermitCounts[neighbourhoodGuid] = 0;
                    neighbourhoodPermitCounts[neighbourhoodGuid]++;
                }
                catch { rejected++; }
            }
        }

        foreach (var (nbhId, count) in neighbourhoodPermitCounts)
        {
            var metric = metrics.FirstOrDefault(m => m.NeighbourhoodId == nbhId);
            if (metric != null)
                metric.DevelopmentPermits12Months = count;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, 0, metrics.Count, rejected);
    }
}
