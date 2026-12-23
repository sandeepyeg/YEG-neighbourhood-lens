using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Importing;
using YegLens.Infrastructure.Persistence;

namespace YegLens.UnitTests;

public class DogBreedImporterTests
{
    private static readonly SocrataColumn[] CurrentSourceColumns =
    [
        new("breed", "BREED", "text"),
        new("count_o_objectid", "COUNT", "number"),
    ];

    [Fact]
    public async Task ImportAsync_CurrentSourceRowsWithIntegralDecimalStrings_ImportsExpectedSnapshots()
    {
        using var db = CreateDb();
        var socrata = new FakeSocrataClient(CurrentSourceColumns,
            """[{"breed":"SHIH TZU","count_o_objectid":"6634.00"},{"breed":"LABRADOR RETRIEVER","count_o_objectid":"5999.00"}]""");
        var importer = CreateImporter(socrata, db);
        var source = CreateSource();

        var result = await importer.ImportAsync(source, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Inserted);
        Assert.Equal(0, result.Updated);
        Assert.Equal(0, result.Rejected);
        var snapshots = await db.DogBreedSnapshots.OrderByDescending(s => s.LicensedCount).ToListAsync();
        Assert.Collection(snapshots,
            first =>
            {
                Assert.Equal("SHIH TZU", first.BreedName);
                Assert.Equal(6634, first.LicensedCount);
                Assert.Equal("City", first.GeographicLevel);
                Assert.Equal("Edmonton", first.GeographicValue);
                Assert.Equal(DateTime.UtcNow.Date, first.SnapshotDate);
            },
            second =>
            {
                Assert.Equal("LABRADOR RETRIEVER", second.BreedName);
                Assert.Equal(5999, second.LicensedCount);
            });
    }

    [Fact]
    public async Task ImportAsync_IntegralJsonNumbersAndCompatibleAliases_AreAccepted()
    {
        using var db = CreateDb();
        var socrata = new FakeSocrataClient(CurrentSourceColumns,
            """
            [
              {"breed":"A","count_o_objectid":12},
              {"breed":"B","count_o_objectid":34.0},
              {"breed":"C","count":56},
              {"breed":"D","license_count":"78.00"}
            ]
            """);
        var importer = CreateImporter(socrata, db);

        var result = await importer.ImportAsync(CreateSource(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(4, result.Inserted);
        Assert.Equal(0, result.Rejected);
        var byBreed = await db.DogBreedSnapshots.ToDictionaryAsync(s => s.BreedName, s => s.LicensedCount);
        Assert.Equal(12, byBreed["A"]);
        Assert.Equal(34, byBreed["B"]);
        Assert.Equal(56, byBreed["C"]);
        Assert.Equal(78, byBreed["D"]);
    }

    [Fact]
    public async Task ImportAsync_MixedValidAndInvalidRows_ReportsAccurateCountersAndKeepsValidRows()
    {
        using var db = CreateDb();
        var longBreed = new string('X', 201);
        var socrata = new FakeSocrataClient(CurrentSourceColumns,
            """
            [
              {"breed":"SHIH TZU","count_o_objectid":"6634.00"},
              {"breed":"FRACTION","count_o_objectid":"6634.50"},
              {"breed":"FRACTION_NUM","count_o_objectid":12.5},
              {"breed":"NEGATIVE","count_o_objectid":"-1"},
              {"breed":"OVERFLOW","count_o_objectid":"99999999999999999999"},
              {"breed":"MALFORMED","count_o_objectid":"abc"},
              {"breed":"MISSING_COUNT"},
              {"breed":"NULL_COUNT","count_o_objectid":null},
              {"breed":"   ","count_o_objectid":"5"},
              {"count_o_objectid":"5"},
              {"breed":"BOOL_COUNT","count_o_objectid":true},
              {"breed":"LABRADOR RETRIEVER","count_o_objectid":"5999.00"},
              {"breed":"shih tzu","count_o_objectid":"9999.00"}
            ]
            """,
            $"[{{\"breed\":\"{longBreed}\",\"count_o_objectid\":\"1\"}}]");
        var importer = CreateImporter(socrata, db);

        var result = await importer.ImportAsync(CreateSource(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Inserted);
        Assert.Equal(0, result.Updated);
        Assert.Equal(12, result.Rejected);
        var snapshots = await db.DogBreedSnapshots.OrderBy(s => s.BreedName).ToListAsync();
        Assert.Collection(snapshots,
            first => { Assert.Equal("LABRADOR RETRIEVER", first.BreedName); Assert.Equal(5999, first.LicensedCount); },
            second => { Assert.Equal("SHIH TZU", second.BreedName); Assert.Equal(6634, second.LicensedCount); });
    }

    [Fact]
    public async Task ImportAsync_AllInvalidRows_RetainsPreviousSnapshotAndReportsAccurateFailure()
    {
        using var db = CreateDb();
        var previous = DogBreedSnapshot.Create(DateTime.UtcNow.Date.AddDays(-1), "SHIH TZU", 100);
        db.DogBreedSnapshots.Add(previous);
        await db.SaveChangesAsync();
        var source = CreateSource();
        source.MarkImportSucceeded(100, DateTime.UtcNow.AddDays(-1), "schema-v1");
        var previousSuccess = source.LastSuccessfulImportUtc;
        var socrata = new FakeSocrataClient(CurrentSourceColumns,
            """[{"breed":"SHIH TZU","count_o_objectid":"12.5"},{"breed":"BROKEN","count_o_objectid":"oops"}]""");
        var importer = CreateImporter(socrata, db);

        var result = await importer.ImportAsync(source, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Contains("from 2 fetched rows (2 rejected)", result.ErrorMessage);
        Assert.DoesNotContain("4 fetched", result.ErrorMessage);
        Assert.Equal(DataSourceStatus.Active, source.Status);
        Assert.Equal(previousSuccess, source.LastSuccessfulImportUtc);
        Assert.Equal(100, source.ImportedRecordCount);
        Assert.Contains("2 fetched rows (2 rejected)", source.FailureMessage);
        var snapshot = await db.DogBreedSnapshots.SingleAsync();
        Assert.Equal(previous.Id, snapshot.Id);
        Assert.Equal(100, snapshot.LicensedCount);
    }

    [Fact]
    public async Task ImportAsync_EmptySource_RetainsPreviousSnapshot()
    {
        using var db = CreateDb();
        db.DogBreedSnapshots.Add(DogBreedSnapshot.Create(DateTime.UtcNow.Date.AddDays(-1), "SHIH TZU", 100));
        await db.SaveChangesAsync();
        var source = CreateSource();
        source.MarkImportSucceeded(100, DateTime.UtcNow.AddDays(-1), "schema-v1");
        var importer = CreateImporter(new FakeSocrataClient(CurrentSourceColumns), db);

        var result = await importer.ImportAsync(source, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Contains("returned no source rows", result.ErrorMessage);
        var snapshot = await db.DogBreedSnapshots.SingleAsync();
        Assert.Equal("SHIH TZU", snapshot.BreedName);
        Assert.Equal(100, snapshot.LicensedCount);
    }

    [Fact]
    public async Task ImportAsync_SameDayReimport_ReplacesSnapshotsWithoutDuplicates()
    {
        using var db = CreateDb();
        var source = CreateSource();
        var first = new FakeSocrataClient(CurrentSourceColumns,
            """[{"breed":"SHIH TZU","count_o_objectid":"6634.00"},{"breed":"BEAGLE","count_o_objectid":"500.00"}]""");
        var second = new FakeSocrataClient(CurrentSourceColumns,
            """[{"breed":"SHIH TZU","count_o_objectid":"7000.00"},{"breed":"POODLE","count_o_objectid":"25.00"}]""");

        var firstResult = await CreateImporter(first, db).ImportAsync(source, CancellationToken.None);
        var secondResult = await CreateImporter(second, db).ImportAsync(source, CancellationToken.None);

        Assert.True(firstResult.IsSuccess);
        Assert.True(secondResult.IsSuccess);
        var snapshots = await db.DogBreedSnapshots.OrderBy(s => s.BreedName).ToListAsync();
        Assert.Collection(snapshots,
            firstRow => { Assert.Equal("POODLE", firstRow.BreedName); Assert.Equal(25, firstRow.LicensedCount); },
            secondRow => { Assert.Equal("SHIH TZU", secondRow.BreedName); Assert.Equal(7000, secondRow.LicensedCount); });
        Assert.Equal(DateTime.UtcNow.Date, snapshots[0].SnapshotDate);
        Assert.Equal(snapshots[0].SnapshotDate, snapshots[1].SnapshotDate);
    }

    [Fact]
    public async Task ImportAsync_MetadataMissingCountColumn_FailsBeforeFetchingRows()
    {
        using var db = CreateDb();
        var socrata = new FakeSocrataClient([new SocrataColumn("breed", "BREED", "text")],
            """[{"breed":"SHIH TZU","count_o_objectid":"6634.00"}]""");
        var importer = CreateImporter(socrata, db);

        var result = await importer.ImportAsync(CreateSource(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Contains("missing a count column", result.ErrorMessage);
        Assert.Equal(0, socrata.RowRequests);
        Assert.Empty(await db.DogBreedSnapshots.ToListAsync());
    }

    private static YegLensDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<YegLensDbContext>()
            .UseInMemoryDatabase($"dog-breeds-{Guid.NewGuid():N}")
            .Options;
        return new YegLensDbContext(options);
    }

    private static DogBreedImporter CreateImporter(ISocrataClient socrata, YegLensDbContext db) =>
        new(socrata, NullLogger<DogBreedImporter>.Instance, new NoopMessageBus(), db);

    private static DataSource CreateSource() =>
        DataSource.Create("dog_breeds", "Dog Breed Count", "b7xu-k2x2", "Pets", null, "monthly");

    private sealed class FakeSocrataClient : ISocrataClient
    {
        private readonly IReadOnlyList<SocrataColumn> _columns;
        private readonly string[] _pages;

        public FakeSocrataClient(IReadOnlyList<SocrataColumn> columns, params string[] pages)
        {
            _columns = columns;
            _pages = pages;
        }

        public int RowRequests { get; private set; }

        public Task<SocrataMetadata> GetMetadataAsync(string datasetId, CancellationToken cancellationToken)
        {
            var metadata = new SocrataMetadata(
                datasetId,
                "Dog Breed Count",
                DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                _columns);
            return Task.FromResult(metadata);
        }

        public async IAsyncEnumerable<string> GetRowsAsync(
            string datasetId,
            int pageSize = 1000,
            [EnumeratorCancellation] CancellationToken cancellationToken = default,
            string? query = null)
        {
            RowRequests++;
            await Task.CompletedTask;
            foreach (var page in _pages)
                yield return page;
        }

        public Task<string> GetGeoJsonAsync(string datasetId, CancellationToken cancellationToken) =>
            Task.FromResult("""{"type":"FeatureCollection","features":[]}""");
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
