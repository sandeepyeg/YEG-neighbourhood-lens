using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using YegLens.Application.Interfaces;
using YegLens.Domain.Events;
using YegLens.Infrastructure.Importing;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Worker;

public interface IImportOrchestrator
{
    Task<bool> RunImportAsync(string datasetKey, CancellationToken ct);
    Task RunAllImportsAsync(CancellationToken ct);
    Task<bool> RebuildAggregatesAsync(bool generateSummaries, CancellationToken ct);
}

public class ImportOrchestrator : IImportOrchestrator
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IMessageBus _messageBus;
    private readonly ILogger<ImportOrchestrator> _logger;

    private static readonly ConcurrentDictionary<string, SemaphoreSlim> ImportLocks = new(StringComparer.OrdinalIgnoreCase);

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
        ["recreation_facilities"] = TimeSpan.FromDays(7),
        ["community_league_halls"] = TimeSpan.FromDays(7),
        ["spray_parks"] = TimeSpan.FromDays(7),
        ["outdoor_pools"] = TimeSpan.FromDays(7),
        ["sports_fields"] = TimeSpan.FromDays(7),
        ["tennis_courts"] = TimeSpan.FromDays(7),
        ["green_shack"] = TimeSpan.FromDays(1),
        ["facility_notifications"] = TimeSpan.FromMinutes(15),
        ["lrt_stations"] = TimeSpan.FromDays(7),
        ["bike_routes"] = TimeSpan.FromDays(7),
        ["trail_closures"] = TimeSpan.FromHours(1),
        ["city_trees"] = TimeSpan.FromDays(30),
        ["naturalized_areas"] = TimeSpan.FromDays(30),
        ["public_washrooms"] = TimeSpan.FromDays(7),
        ["pet_licenses"] = TimeSpan.FromDays(7),
        ["dog_breeds"] = TimeSpan.FromDays(30),
        ["off_leash_areas"] = TimeSpan.FromDays(7),
        ["snow_clearing"] = TimeSpan.FromMinutes(15),
    };

    public ImportOrchestrator(IServiceScopeFactory scopeFactory, IMessageBus messageBus, ILogger<ImportOrchestrator> logger)
    {
        _scopeFactory = scopeFactory;
        _messageBus = messageBus;
        _logger = logger;
    }

    public async Task<bool> RunImportAsync(string datasetKey, CancellationToken ct)
    {
        var semaphore = ImportLocks.GetOrAdd(datasetKey, _ => new SemaphoreSlim(1, 1));

        if (!await semaphore.WaitAsync(TimeSpan.Zero, ct))
        {
            _logger.LogInformation("Import for {Key} is already in progress, skipping duplicate request", datasetKey);
            return false;
        }

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<YegLensDbContext>();

            var source = await db.DataSources
                .FirstOrDefaultAsync(d => d.Key == datasetKey && d.Enabled, ct);

            if (source == null)
            {
                _logger.LogWarning("Dataset {Key} not found or disabled", datasetKey);
                return false;
            }

            var importer = ResolveImporter(scope, datasetKey);
            if (importer == null)
            {
                _logger.LogWarning("No importer found for dataset key {Key}", datasetKey);
                return false;
            }

            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var result = await importer.ImportAsync(source, ct);

            if (result.IsSuccess)
            {
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);

                await _messageBus.PublishAsync(
                    new DatasetImportCompleted(source.Id, datasetKey, result.Inserted + result.Updated), ct);

                _logger.LogInformation("Import {Key} succeeded: {Inserted} inserted, {Updated} updated, {Rejected} rejected",
                    datasetKey, result.Inserted, result.Updated, result.Rejected);
                return true;
            }

            await transaction.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            var failedSource = await db.DataSources.FirstAsync(s => s.Id == source.Id, ct);
            failedSource.MarkImportFailed(result.ErrorMessage ?? "Import failed");
            await db.SaveChangesAsync(ct);

            await _messageBus.PublishAsync(
                new DatasetImportFailed(source.Id, datasetKey, result.ErrorMessage ?? "Import failed"), ct);

            _logger.LogWarning("Import {Key} finished with failure: {Error}", datasetKey, result.ErrorMessage);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Import {Key} failed", datasetKey);
            return false;
        }
        finally
        {
            semaphore.Release();
        }
    }

    public async Task RunAllImportsAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<YegLensDbContext>();

        var sources = await db.DataSources
            .Where(d => d.Enabled)
            .OrderBy(d => d.Key == "neighbourhoods" ? 0 : 1)
            .ToListAsync(ct);

        foreach (var source in sources)
        {
            if (ct.IsCancellationRequested) break;
            await RunImportAsync(source.Key, ct);
        }
    }

    public async Task<bool> RebuildAggregatesAsync(bool generateSummaries, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var aggregation = scope.ServiceProvider.GetRequiredService<AggregationService>();
        await aggregation.RebuildAllAsync(generateSummaries, ct);
        _logger.LogInformation("Aggregation rebuild complete (generateSummaries={GenSummaries})", generateSummaries);
        return true;
    }

    public static bool IsDueForImport(Domain.Entities.DataSource source, DateTime now)
    {
        if (source.LastSuccessfulImportUtc == null)
            return true;

        var schedule = DefaultSchedules.GetValueOrDefault(source.Key, TimeSpan.FromDays(1));
        return now - source.LastSuccessfulImportUtc.Value >= schedule;
    }

    public static BaseImporter? ResolveImporter(IServiceScope scope, string key) => key switch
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
        "recreation_facilities" => scope.ServiceProvider.GetRequiredService<RecreationFacilityImporter>(),
        "community_league_halls" => scope.ServiceProvider.GetRequiredService<CommunityLeagueHallImporter>(),
        "spray_parks" => scope.ServiceProvider.GetRequiredService<SprayParkImporter>(),
        "outdoor_pools" => scope.ServiceProvider.GetRequiredService<OutdoorPoolImporter>(),
        "sports_fields" => scope.ServiceProvider.GetRequiredService<SportsFieldImporter>(),
        "tennis_courts" => scope.ServiceProvider.GetRequiredService<TennisCourtImporter>(),
        "green_shack" => scope.ServiceProvider.GetRequiredService<GreenShackImporter>(),
        "facility_notifications" => scope.ServiceProvider.GetRequiredService<FacilityNotificationImporter>(),
        "lrt_stations" => scope.ServiceProvider.GetRequiredService<LrtStationImporter>(),
        "bike_routes" => scope.ServiceProvider.GetRequiredService<BikeRouteImporter>(),
        "trail_closures" => scope.ServiceProvider.GetRequiredService<TrailAndParkClosureImporter>(),
        "city_trees" => scope.ServiceProvider.GetRequiredService<CityTreeImporter>(),
        "naturalized_areas" => scope.ServiceProvider.GetRequiredService<NaturalizedAreaImporter>(),
        "public_washrooms" => scope.ServiceProvider.GetRequiredService<PublicWashroomImporter>(),
        "pet_licenses" => scope.ServiceProvider.GetRequiredService<PetLicenseImporter>(),
        "dog_breeds" => scope.ServiceProvider.GetRequiredService<DogBreedImporter>(),
        "off_leash_areas" => scope.ServiceProvider.GetRequiredService<OffLeashAreaImporter>(),
        "snow_clearing" => scope.ServiceProvider.GetRequiredService<SnowClearingImporter>(),
        _ => null
    };
}
