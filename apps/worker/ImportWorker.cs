using Microsoft.EntityFrameworkCore;
using YegLens.Infrastructure.Importing;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Worker;

public class ImportWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ImportWorker> _logger;

    private static readonly Dictionary<string, TimeSpan> DefaultSchedules = new()
    {
        ["neighbourhoods"] = TimeSpan.FromDays(7),
        ["parks"] = TimeSpan.FromDays(7),
        ["playgrounds"] = TimeSpan.FromDays(7),
        ["libraries"] = TimeSpan.FromDays(7),
        ["transit_stops"] = TimeSpan.FromDays(7),
        ["schools"] = TimeSpan.FromDays(7),
        ["311_requests"] = TimeSpan.FromHours(24),
        ["building_permits"] = TimeSpan.FromHours(24),
        ["development_permits"] = TimeSpan.FromHours(24),
        ["traffic_disruptions"] = TimeSpan.FromMinutes(30),
        ["current_assessments"] = TimeSpan.FromDays(30),
        ["historical_assessments"] = TimeSpan.FromDays(365),
    };

    public ImportWorker(IServiceScopeFactory scopeFactory, ILogger<ImportWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Import worker starting");

        // Run an initial full import, then poll on schedules
        await RunAllImportsAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTime.UtcNow;
            await RunScheduledImportsAsync(now, stoppingToken);
            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
    }

    private async Task RunAllImportsAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<YegLensDbContext>();

        var sourcesList = await db.DataSources.Where(d => d.Enabled).ToListAsync(ct);
        var sources = sourcesList.OrderBy(s => s.Key == "neighbourhoods" ? 0 : 1).ToList();

        foreach (var source in sources)
        {
            var importer = GetImporter(scope, source.Key);
            if (importer == null) continue;

            try
            {
                await importer.ImportAsync(source, ct);
                await db.SaveChangesAsync(ct);
                _logger.LogInformation("Import {Key} succeeded", source.Key);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Import {Key} failed", source.Key);
                try
                {
                    await db.SaveChangesAsync(ct);
                }
                catch (Exception dbEx)
                {
                    _logger.LogError(dbEx, "Failed to save failed status for import {Key}", source.Key);
                }
            }
        }

        // Run aggregation after all imports
        var aggregation = scope.ServiceProvider.GetRequiredService<AggregationService>();
        await aggregation.RebuildAllAsync(ct);
    }

    private async Task RunScheduledImportsAsync(DateTime now, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<YegLensDbContext>();

        var sourcesList = await db.DataSources.Where(d => d.Enabled).ToListAsync(ct);
        var sources = sourcesList.OrderBy(s => s.Key == "neighbourhoods" ? 0 : 1).ToList();

        foreach (var source in sources)
        {
            var schedule = DefaultSchedules.GetValueOrDefault(source.Key, TimeSpan.FromDays(1));
            if (source.LastSuccessfulImportUtc != null && now - source.LastSuccessfulImportUtc.Value < schedule)
                continue;

            var importer = GetImporter(scope, source.Key);
            if (importer == null) continue;

            try
            {
                await importer.ImportAsync(source, ct);
                await db.SaveChangesAsync(ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Scheduled import {Key} failed", source.Key);
                try
                {
                    await db.SaveChangesAsync(ct);
                }
                catch (Exception dbEx)
                {
                    _logger.LogError(dbEx, "Failed to save failed status for scheduled import {Key}", source.Key);
                }
            }
        }

        // Re-run aggregation after imports
        var aggregation = scope.ServiceProvider.GetRequiredService<AggregationService>();
        await aggregation.RebuildAllAsync(ct);
    }

    private static BaseImporter? GetImporter(IServiceScope scope, string key) => key switch
    {
        "neighbourhoods" => scope.ServiceProvider.GetRequiredService<NeighbourhoodImporter>(),
        "current_assessments" => scope.ServiceProvider.GetRequiredService<PropertyAssessmentImporter>(),
        "building_permits" => scope.ServiceProvider.GetRequiredService<BuildingPermitImporter>(),
        "traffic_disruptions" => scope.ServiceProvider.GetRequiredService<TrafficDisruptionImporter>(),
        "311_requests" => scope.ServiceProvider.GetRequiredService<ServiceRequestImporter>(),
        "parks" => scope.ServiceProvider.GetRequiredService<ParkImporter>(),
        "playgrounds" => scope.ServiceProvider.GetRequiredService<PlaygroundImporter>(),
        "libraries" => scope.ServiceProvider.GetRequiredService<LibraryImporter>(),
        "transit_stops" => scope.ServiceProvider.GetRequiredService<TransitStopImporter>(),
        "schools" => scope.ServiceProvider.GetRequiredService<SchoolImporter>(),
        "development_permits" => scope.ServiceProvider.GetRequiredService<DevelopmentPermitImporter>(),
        "historical_assessments" => scope.ServiceProvider.GetRequiredService<HistoricalAssessmentImporter>(),
        _ => null
    };
}
