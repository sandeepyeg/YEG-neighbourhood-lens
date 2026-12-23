using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;
using YegLens.Infrastructure.Data;
using YegLens.Infrastructure.Importing;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Worker;

public class ImportWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly NpgsqlDataSource _dataSource;
    private readonly IImportOrchestrator _orchestrator;
    private readonly ILogger<ImportWorker> _logger;
    private readonly bool _automaticImportsEnabled;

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

    private static readonly string[] InitialUiDataSourceOrder =
    [
        "neighbourhoods",
        "current_assessments",
        "historical_assessments",
        "parks",
        "playgrounds",
        "libraries",
        "schools",
        "transit_stops",
        "lrt_stations",
        "bike_routes",
        "building_permits",
        "development_permits",
        "traffic_disruptions",
        "311_requests",
        "recreation_facilities",
        "community_league_halls",
        "spray_parks",
        "outdoor_pools",
        "sports_fields",
        "tennis_courts",
        "city_trees",
        "naturalized_areas",
        "public_washrooms",
        "pet_licenses",
    ];

    private static readonly IReadOnlyDictionary<string, int> InitialUiDataSourceRank =
        InitialUiDataSourceOrder
            .Select((key, index) => new { key, index })
            .ToDictionary(item => item.key, item => item.index);

    public ImportWorker(
        IServiceScopeFactory scopeFactory,
        NpgsqlDataSource dataSource,
        IImportOrchestrator orchestrator,
        ILogger<ImportWorker> logger,
        IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _dataSource = dataSource;
        _orchestrator = orchestrator;
        _logger = logger;
        // Default true keeps existing production behaviour. Setting
        // Worker:AutomaticImportsEnabled=false pauses only automatic startup and
        // scheduled imports. ImportCommandConsumer remains active and still accepts
        // any queued/requested ImportDatasetRequested, ImportAllDatasetsRequested or
        // AggregationRebuildRequested command.
        _automaticImportsEnabled = configuration.GetValue<bool?>("Worker:AutomaticImportsEnabled") ?? true;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Import worker starting (automaticImportsEnabled={AutomaticImportsEnabled})",
            _automaticImportsEnabled);

        await WaitForSeededDatabaseAsync(stoppingToken);

        if (!_automaticImportsEnabled)
        {
            _logger.LogInformation(
                "Automatic startup/scheduled imports are paused (Worker:AutomaticImportsEnabled=false). " +
                "The command consumer remains active and will still process queued or requested " +
                "ImportDatasetRequested, ImportAllDatasetsRequested or AggregationRebuildRequested messages; " +
                "inspect yeglens.import.commands and coordinate before triggering an import.");
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
            return;
        }

        await RunStartupImportsAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTime.UtcNow;
            await RunScheduledImportsAsync(now, stoppingToken);
            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
    }

    private async Task WaitForSeededDatabaseAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<YegLensDbContext>();

                if (await IsDataSourceSeedAvailableAsync(db, ct))
                {
                    await _dataSource.ReloadTypesAsync(ct);
                    NpgsqlConnection.ClearAllPools();
                    _logger.LogInformation("Database seed is available; imports can start");
                    return;
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Database is not ready for imports yet");
            }

            _logger.LogInformation("Waiting for API migrations and seed data before imports start");
            await Task.Delay(TimeSpan.FromSeconds(5), ct);
        }
    }

    private static async Task<bool> IsDataSourceSeedAvailableAsync(YegLensDbContext db, CancellationToken ct)
    {
        if (!await db.Database.CanConnectAsync(ct))
        {
            return false;
        }

        var connection = db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync(ct);
        }

        await using var tableCommand = connection.CreateCommand();
        tableCommand.CommandText = "SELECT to_regclass('public.\"DataSources\"') IS NOT NULL";
        var tableExists = await tableCommand.ExecuteScalarAsync(ct);
        if (tableExists is not true)
        {
            return false;
        }

        return await db.DataSources.AnyAsync(ct);
    }

    private async Task RunStartupImportsAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<YegLensDbContext>();

        await SyncDataSourceDefinitionsAsync(db, ct);

        var now = DateTime.UtcNow;
        var sources = await db.DataSources
            .Where(d => d.Enabled)
            .ToListAsync(ct);

        var initialSources = sources
            .Where(s => InitialUiDataSourceRank.ContainsKey(s.Key))
            .Where(s => IsDueForImport(s, now))
            .OrderBy(s => InitialUiDataSourceRank[s.Key])
            .ToList();

        var remainingSources = sources
            .Where(s => !InitialUiDataSourceRank.ContainsKey(s.Key))
            .Where(s => IsDueForImport(s, now))
            .OrderBy(s => s.Key)
            .ToList();

        var aggregation = scope.ServiceProvider.GetRequiredService<AggregationService>();
        var initialImportSucceeded = false;
        var remainingImportSucceeded = false;

        var neighbourhoodSource = initialSources.FirstOrDefault(s => s.Key == "neighbourhoods");
        if (neighbourhoodSource != null)
        {
            initialImportSucceeded |= await _orchestrator.RunImportAsync(neighbourhoodSource.Key, ct);
            await aggregation.RebuildAllAsync(generateSummaries: false, cancellationToken: ct);
        }

        foreach (var source in initialSources.Where(s => s.Key != "neighbourhoods"))
        {
            initialImportSucceeded |= await _orchestrator.RunImportAsync(source.Key, ct);
        }

        if (initialImportSucceeded)
        {
            // Publish usable first-page metrics before large secondary imports continue.
            await aggregation.RebuildAllAsync(generateSummaries: true, cancellationToken: ct);
        }

        foreach (var source in remainingSources)
        {
            remainingImportSucceeded |= await _orchestrator.RunImportAsync(source.Key, ct);
        }

        if (remainingImportSucceeded)
        {
            await aggregation.RebuildAllAsync(generateSummaries: false, cancellationToken: ct);
        }
    }

    private static async Task SyncDataSourceDefinitionsAsync(YegLensDbContext db, CancellationToken ct)
    {
        var registryEntries = DatasetRegistry.Entries.ToDictionary(entry => entry.Key, StringComparer.OrdinalIgnoreCase);
        var registryKeys = registryEntries.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var sources = await db.DataSources.ToListAsync(ct);

        var changed = false;
        foreach (var source in sources.Where(source => registryEntries.ContainsKey(source.Key)))
        {
            changed |= source.SyncDefinitionFrom(registryEntries[source.Key]);
        }

        foreach (var source in sources.Where(source => !registryKeys.Contains(source.Key) && source.Enabled))
        {
            source.Disable("Source removed from dataset registry");
            changed = true;
        }

        var existingKeys = sources.Select(source => source.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missingSources = DatasetRegistry.Entries
            .Where(entry => !existingKeys.Contains(entry.Key))
            .ToList();
        if (missingSources.Count > 0)
        {
            db.DataSources.AddRange(missingSources);
            changed = true;
        }

        if (changed)
            await db.SaveChangesAsync(ct);
    }

    private async Task RunScheduledImportsAsync(DateTime now, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<YegLensDbContext>();

        var sourcesList = await db.DataSources.Where(d => d.Enabled).ToListAsync(ct);
        var sources = sourcesList.OrderBy(s => s.Key == "neighbourhoods" ? 0 : 1).ToList();
        var anyImportSucceeded = false;

        foreach (var source in sources)
        {
            if (!IsDueForImport(source, now))
                continue;

            anyImportSucceeded |= await _orchestrator.RunImportAsync(source.Key, ct);
        }

        if (anyImportSucceeded)
        {
            var aggregation = scope.ServiceProvider.GetRequiredService<AggregationService>();
            await aggregation.RebuildAllAsync(generateSummaries: true, cancellationToken: ct);
        }
    }

    private static bool IsDueForImport(YegLens.Domain.Entities.DataSource source, DateTime now)
    {
        if (source.LastSuccessfulImportUtc == null)
            return true;

        var schedule = DefaultSchedules.GetValueOrDefault(source.Key, TimeSpan.FromDays(1));
        return now - source.LastSuccessfulImportUtc.Value >= schedule;
    }

    private async Task<bool> RunImportAsync(
        IServiceScope scope,
        YegLensDbContext db,
        YegLens.Domain.Entities.DataSource source,
        CancellationToken ct)
    {
        var importer = GetImporter(scope, source.Key);
        if (importer == null) return false;

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var result = await importer.ImportAsync(source, ct);
            if (result.IsSuccess)
            {
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
                _logger.LogInformation("Import {Key} succeeded", source.Key);
                return true;
            }

            await transaction.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            var failedSource = await db.DataSources.FirstAsync(s => s.Id == source.Id, ct);
            failedSource.MarkImportFailed(result.ErrorMessage ?? "Import failed");
            await db.SaveChangesAsync(ct);
            _logger.LogWarning("Import {Key} finished with failure status: {Error}", source.Key, result.ErrorMessage);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Import {Key} failed", source.Key);
            try
            {
                db.ChangeTracker.Clear();
                var failedSource = await db.DataSources.FirstOrDefaultAsync(s => s.Id == source.Id, ct);
                if (failedSource == null)
                    return false;

                failedSource.MarkImportFailed(ex.Message);
                await db.SaveChangesAsync(ct);
            }
            catch (Exception dbEx)
            {
                _logger.LogError(dbEx, "Failed to save failed status for import {Key}", source.Key);
            }
        }

        return false;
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
