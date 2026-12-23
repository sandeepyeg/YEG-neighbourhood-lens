using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Importing;
using YegLens.Infrastructure.Persistence;
using YegLens.Worker;

namespace YegLens.IntegrationTests;

[Collection("RelationalTests")]
public class DogBreedRelationalTests
{
    private const string RequiredDatabaseName = "yeg_relational_test";

    private static readonly SocrataColumn[] CurrentSourceColumns =
    [
        new("breed", "BREED", "text"),
        new("count_o_objectid", "COUNT", "number"),
    ];

    [Fact]
    public async Task Orchestrator_DogBreedImport_UpdatesStatusCountSchedule_AndSameDayReimportAvoidsDuplicates()
    {
        var connectionString = GetDisposableConnectionString();
        var socrata = new FakeSocrataClient(CurrentSourceColumns,
            """[{"breed":"SHIH TZU","count_o_objectid":"6634.00"},{"breed":"LABRADOR RETRIEVER","count_o_objectid":"5999.00"},{"breed":"BEAGLE","count_o_objectid":"500.00"}]""");
        using var provider = BuildProvider(connectionString, socrata);

        await ResetDatabaseAsync(provider);
        using (var scope = provider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<YegLensDbContext>();
            db.DataSources.Add(CreateSource());
            db.DogBreedSnapshots.Add(DogBreedSnapshot.Create(DateTime.UtcNow.Date.AddDays(-1), "OLD BREED", 1));
            await db.SaveChangesAsync();
        }

        var startedUtc = DateTime.UtcNow;
        var orchestrator = provider.GetRequiredService<IImportOrchestrator>();
        Assert.True(await orchestrator.RunImportAsync("dog_breeds", CancellationToken.None));

        using (var scope = provider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<YegLensDbContext>();
            var source = await db.DataSources.SingleAsync(d => d.Key == "dog_breeds");
            Assert.Equal(DataSourceStatus.Active, source.Status);
            Assert.Null(source.FailureMessage);
            Assert.Equal(3, source.ImportedRecordCount);
            Assert.NotNull(source.LastSuccessfulImportUtc);
            Assert.True(source.LastSuccessfulImportUtc >= startedUtc.AddSeconds(-1));
            Assert.False(ImportOrchestrator.IsDueForImport(source, DateTime.UtcNow.AddDays(29)));
            Assert.True(ImportOrchestrator.IsDueForImport(source, DateTime.UtcNow.AddDays(31)));

            var snapshots = await db.DogBreedSnapshots.OrderByDescending(s => s.LicensedCount).ToListAsync();
            Assert.Equal(3, snapshots.Count);
            Assert.Equal(6634, snapshots[0].LicensedCount);
            Assert.Equal("SHIH TZU", snapshots[0].BreedName);
            Assert.All(snapshots, s =>
            {
                Assert.Equal("City", s.GeographicLevel);
                Assert.Equal("Edmonton", s.GeographicValue);
                Assert.Equal(DateTime.UtcNow.Date, s.SnapshotDate);
            });
        }

        // Second import on the same day replaces the snapshot without a unique-key failure.
        socrata.SetRows(
            """[{"breed":"SHIH TZU","count_o_objectid":"7000.00"},{"breed":"POODLE","count_o_objectid":"25.00"}]""");
        Assert.True(await orchestrator.RunImportAsync("dog_breeds", CancellationToken.None));

        using (var scope = provider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<YegLensDbContext>();
            var source = await db.DataSources.SingleAsync(d => d.Key == "dog_breeds");
            Assert.Equal(2, source.ImportedRecordCount);
            var snapshots = await db.DogBreedSnapshots.OrderBy(s => s.BreedName).ToListAsync();
            Assert.Collection(snapshots,
                first => { Assert.Equal("POODLE", first.BreedName); Assert.Equal(25, first.LicensedCount); },
                second => { Assert.Equal("SHIH TZU", second.BreedName); Assert.Equal(7000, second.LicensedCount); });
            Assert.Single(snapshots.Select(s => s.SnapshotDate).Distinct());
        }
    }

    [Fact]
    public async Task Orchestrator_DatabaseFailureDuringSnapshotReplacement_RollsBackAndPreservesLastGoodSnapshot()
    {
        var connectionString = GetDisposableConnectionString();
        var socrata = new FakeSocrataClient(CurrentSourceColumns,
            """[{"breed":"SHIH TZU","count_o_objectid":"6634.00"},{"breed":"BEAGLE","count_o_objectid":"500.00"}]""");
        using var provider = BuildProvider(connectionString, socrata);

        await ResetDatabaseAsync(provider);
        using (var scope = provider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<YegLensDbContext>();
            var source = CreateSource();
            source.MarkImportSucceeded(2, DateTime.UtcNow.AddDays(-1), "schema-v1");
            db.DataSources.Add(source);
            db.DogBreedSnapshots.Add(DogBreedSnapshot.Create(DateTime.UtcNow.Date.AddDays(-1), "SHIH TZU", 6634));
            db.DogBreedSnapshots.Add(DogBreedSnapshot.Create(DateTime.UtcNow.Date.AddDays(-1), "BEAGLE", 500));
            await db.SaveChangesAsync();

            // Simulate a relational failure after the old snapshot rows have been deleted and
            // after the first new row has been inserted, inside the import transaction.
            await db.Database.ExecuteSqlRawAsync("""
                CREATE OR REPLACE FUNCTION yeg_test_fail_dog_insert() RETURNS trigger AS $$
                BEGIN
                  IF NEW."BreedName" = 'FAIL BREED' THEN
                    RAISE EXCEPTION 'simulated insert failure for relational rollback test';
                  END IF;
                  RETURN NEW;
                END;
                $$ LANGUAGE plpgsql;
                """);
            await db.Database.ExecuteSqlRawAsync("""
                CREATE TRIGGER yeg_test_fail_dog_insert
                BEFORE INSERT ON "DogBreedSnapshots"
                FOR EACH ROW EXECUTE FUNCTION yeg_test_fail_dog_insert();
                """);
        }

        try
        {
            socrata.SetRows(
                """[{"breed":"SHIH TZU","count_o_objectid":"7000.00"},{"breed":"FAIL BREED","count_o_objectid":"5.00"},{"breed":"LABRADOR RETRIEVER","count_o_objectid":"5999.00"}]""");
            var orchestrator = provider.GetRequiredService<IImportOrchestrator>();

            var succeeded = await orchestrator.RunImportAsync("dog_breeds", CancellationToken.None);

            Assert.False(succeeded);
            using var verifyScope = provider.CreateScope();
            var db = verifyScope.ServiceProvider.GetRequiredService<YegLensDbContext>();
            var snapshots = await db.DogBreedSnapshots.OrderBy(s => s.BreedName).ToListAsync();
            Assert.Collection(snapshots,
                first => { Assert.Equal("BEAGLE", first.BreedName); Assert.Equal(500, first.LicensedCount); Assert.Equal(DateTime.UtcNow.Date.AddDays(-1), first.SnapshotDate); },
                second => { Assert.Equal("SHIH TZU", second.BreedName); Assert.Equal(6634, second.LicensedCount); Assert.Equal(DateTime.UtcNow.Date.AddDays(-1), second.SnapshotDate); });

            var source = await db.DataSources.SingleAsync(d => d.Key == "dog_breeds");
            Assert.Equal(DataSourceStatus.Active, source.Status);
            Assert.Equal(2, source.ImportedRecordCount);
            Assert.False(string.IsNullOrWhiteSpace(source.FailureMessage));
            Assert.Contains("saving the entity", source.FailureMessage);
        }
        finally
        {
            using var cleanupScope = provider.CreateScope();
            var cleanupDb = cleanupScope.ServiceProvider.GetRequiredService<YegLensDbContext>();
            await cleanupDb.Database.ExecuteSqlRawAsync(
                """DROP TRIGGER IF EXISTS yeg_test_fail_dog_insert ON "DogBreedSnapshots";""");
            await cleanupDb.Database.ExecuteSqlRawAsync("""DROP FUNCTION IF EXISTS yeg_test_fail_dog_insert();""");
        }
    }

    [Fact]
    public async Task Orchestrator_MidStreamSourceFailure_RollsBackAndPreservesLastGoodSnapshot()
    {
        var connectionString = GetDisposableConnectionString();
        var socrata = new FakeSocrataClient(CurrentSourceColumns,
            """[{"breed":"SHIH TZU","count_o_objectid":"6634.00"},{"breed":"BEAGLE","count_o_objectid":"500.00"}]""",
            """[{"breed":"POODLE","count_o_objectid":"25.00"}]""")
        {
            ThrowOnSecondPage = true,
        };
        using var provider = BuildProvider(connectionString, socrata);

        await ResetDatabaseAsync(provider);
        using (var scope = provider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<YegLensDbContext>();
            var source = CreateSource();
            source.MarkImportSucceeded(2, DateTime.UtcNow.AddDays(-1), "schema-v1");
            db.DataSources.Add(source);
            db.DogBreedSnapshots.Add(DogBreedSnapshot.Create(DateTime.UtcNow.Date.AddDays(-1), "SHIH TZU", 6634));
            db.DogBreedSnapshots.Add(DogBreedSnapshot.Create(DateTime.UtcNow.Date.AddDays(-1), "BEAGLE", 500));
            await db.SaveChangesAsync();
        }

        var orchestrator = provider.GetRequiredService<IImportOrchestrator>();
        var succeeded = await orchestrator.RunImportAsync("dog_breeds", CancellationToken.None);

        Assert.False(succeeded);
        using var verifyScope = provider.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<YegLensDbContext>();
        var snapshots = await verifyDb.DogBreedSnapshots.OrderBy(s => s.BreedName).ToListAsync();
        Assert.Collection(snapshots,
            first => { Assert.Equal("BEAGLE", first.BreedName); Assert.Equal(500, first.LicensedCount); },
            second => { Assert.Equal("SHIH TZU", second.BreedName); Assert.Equal(6634, second.LicensedCount); });
        var failedSource = await verifyDb.DataSources.SingleAsync(d => d.Key == "dog_breeds");
        Assert.Equal(DataSourceStatus.Active, failedSource.Status);
        Assert.Contains("simulated mid-stream failure", failedSource.FailureMessage);
    }

    [Fact]
    public async Task ImportWorker_AutomaticImportsDisabled_SkipsStartupAndScheduledImports()
    {
        var connectionString = GetDisposableConnectionString();
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
        services.AddDbContext<YegLensDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql => npgsql.UseNetTopologySuite()));
        using var provider = services.BuildServiceProvider();

        using (var scope = provider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<YegLensDbContext>();
            await db.Database.EnsureDeletedAsync();
            await db.Database.EnsureCreatedAsync();
            db.DataSources.Add(CreateSource());
            await db.SaveChangesAsync();
        }

        var orchestrator = new CountingOrchestrator();
        var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
        dataSourceBuilder.UseNetTopologySuite();
        await using var dataSource = dataSourceBuilder.Build();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Worker:AutomaticImportsEnabled"] = "false",
            })
            .Build();
        var worker = new ImportWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            dataSource,
            orchestrator,
            NullLogger<ImportWorker>.Instance,
            configuration);

        await worker.StartAsync(CancellationToken.None);
        await Task.Delay(600);
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(0, orchestrator.RunImportCalls);
        Assert.Equal(0, orchestrator.RunAllCalls);
        Assert.Equal(0, orchestrator.RebuildCalls);
    }

    private static string GetDisposableConnectionString()
    {
        var connectionString = Environment.GetEnvironmentVariable("YEG_RELATIONAL_TEST_DB");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Relational dog-breed tests require a disposable PostGIS PostgreSQL database named " +
                "'yeg_relational_test'. Set YEG_RELATIONAL_TEST_DB to its connection string.");
        }

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        if (!string.Equals(builder.Database, RequiredDatabaseName, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Relational tests refuse to run against database '{builder.Database}'; " +
                $"the disposable test database must be named exactly '{RequiredDatabaseName}'.");
        }

        return connectionString;
    }

    private static ServiceProvider BuildProvider(string connectionString, FakeSocrataClient socrata)
    {
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
        services.AddDbContext<YegLensDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql => npgsql.UseNetTopologySuite()));
        services.AddScoped<DogBreedImporter>();
        services.AddSingleton<ISocrataClient>(socrata);
        services.AddSingleton<IMessageBus>(new NoopMessageBus());
        services.AddSingleton<IImportOrchestrator, ImportOrchestrator>();
        return services.BuildServiceProvider();
    }

    private static async Task ResetDatabaseAsync(ServiceProvider provider)
    {
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<YegLensDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.EnsureCreatedAsync();
    }

    private static DataSource CreateSource() =>
        DataSource.Create("dog_breeds", "Dog Breed Count", "b7xu-k2x2", "Pets", null, "monthly");

    private sealed class FakeSocrataClient : ISocrataClient
    {
        private readonly IReadOnlyList<SocrataColumn> _columns;
        private string[] _pages;

        public FakeSocrataClient(IReadOnlyList<SocrataColumn> columns, params string[] pages)
        {
            _columns = columns;
            _pages = pages;
        }

        public bool ThrowOnSecondPage { get; init; }

        public void SetRows(params string[] pages) => _pages = pages;

        public Task<SocrataMetadata> GetMetadataAsync(string datasetId, CancellationToken cancellationToken) =>
            Task.FromResult(new SocrataMetadata(
                datasetId,
                "Dog Breed Count",
                DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                _columns));

        public async IAsyncEnumerable<string> GetRowsAsync(
            string datasetId,
            int pageSize = 1000,
            [EnumeratorCancellation] CancellationToken cancellationToken = default,
            string? query = null)
        {
            await Task.CompletedTask;
            for (var index = 0; index < _pages.Length; index++)
            {
                if (ThrowOnSecondPage && index == 1)
                    throw new HttpRequestException("simulated mid-stream failure");
                yield return _pages[index];
            }
        }

        public Task<string> GetGeoJsonAsync(string datasetId, CancellationToken cancellationToken) =>
            Task.FromResult("""{"type":"FeatureCollection","features":[]}""");
    }

    private sealed class CountingOrchestrator : IImportOrchestrator
    {
        public int RunImportCalls { get; private set; }
        public int RunAllCalls { get; private set; }
        public int RebuildCalls { get; private set; }

        public Task<bool> RunImportAsync(string datasetKey, CancellationToken ct)
        {
            RunImportCalls++;
            return Task.FromResult(true);
        }

        public Task RunAllImportsAsync(CancellationToken ct)
        {
            RunAllCalls++;
            return Task.CompletedTask;
        }

        public Task<bool> RebuildAggregatesAsync(bool generateSummaries, CancellationToken ct)
        {
            RebuildCalls++;
            return Task.FromResult(true);
        }
    }

    private sealed class NoopMessageBus : IMessageBus
    {
        public bool IsConnected => true;

        public Task PublishAsync<T>(T message, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task SubscribeAsync(
            string queueName,
            IReadOnlyCollection<string> routingKeys,
            Func<MessageContext, CancellationToken, Task> handler,
            CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
