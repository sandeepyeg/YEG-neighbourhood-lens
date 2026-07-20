using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging.Abstractions;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Importing;
using YegLens.Application.Interfaces;

namespace YegLens.UnitTests;

public class DataSourceFailureStatusTests
{
    [Fact]
    public void MarkImportFailed_WithPreviousSuccess_KeepsSourceActive()
    {
        var source = DataSource.Create("playgrounds", "Playgrounds", "9nqb-w48x", "Parks");
        source.MarkImportSucceeded(407, DateTime.UtcNow.AddDays(-1), "schema-v1");

        source.MarkImportFailed("City API returned no usable rows");

        Assert.Equal(DataSourceStatus.Active, source.Status);
        Assert.NotNull(source.LastSuccessfulImportUtc);
        Assert.Equal("City API returned no usable rows", source.FailureMessage);
    }

    [Fact]
    public void MarkImportFailed_WithoutPreviousSuccess_MarksSourceError()
    {
        var source = DataSource.Create("playgrounds", "Playgrounds", "9nqb-w48x", "Parks");

        source.MarkImportFailed("City API returned no usable rows");

        Assert.Equal(DataSourceStatus.Error, source.Status);
        Assert.Null(source.LastSuccessfulImportUtc);
    }
}

public class BaseImporterSafetyTests
{
    [Fact]
    public async Task ImportAsync_RequiredDatasetWithNoRows_FailsAndKeepsLastGoodSourceActive()
    {
        var source = DataSource.Create("required_source", "Required Source", "test-dataset", "Test");
        source.MarkImportSucceeded(10, DateTime.UtcNow.AddDays(-1), "schema-v1");
        var importer = new EmptyRequiredImporter(new FakeSocrataClient());

        var result = await importer.ImportAsync(source, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(DataSourceStatus.Active, source.Status);
        Assert.Equal(10, source.ImportedRecordCount);
        Assert.NotNull(source.LastSuccessfulImportUtc);
        Assert.Contains("returned no source rows", source.FailureMessage);
    }

    [Fact]
    public async Task ImportAsync_NoRowsUnusable_FailsAndMarksError()
    {
        var source = DataSource.Create("required_source", "Required Source", "test-dataset", "Test");
        var importer = new EmptyRequiredImporter(new FakeSocrataClient());

        var result = await importer.ImportAsync(source, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(DataSourceStatus.Error, source.Status);
        Assert.Null(source.LastSuccessfulImportUtc);
    }

    private sealed class EmptyRequiredImporter : BaseImporter
    {
        public EmptyRequiredImporter(ISocrataClient socrata)
            : base(socrata, NullLogger.Instance, new NoopMessageBus())
        {
        }

        public override string DatasetKey => "required_source";

        protected override bool RequiresUsableRecords => true;

        protected override Task<(int fetched, int inserted, int updated, int rejected)> ImportDataAsync(
            SocrataMetadata metadata,
            ImportBatch batch,
            CancellationToken cancellationToken)
        {
            return Task.FromResult((0, 0, 0, 0));
        }
    }

    private sealed class FakeSocrataClient : ISocrataClient
    {
        public Task<SocrataMetadata> GetMetadataAsync(string datasetId, CancellationToken cancellationToken)
        {
            var metadata = new SocrataMetadata(
                datasetId,
                "Test Dataset",
                DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                [new SocrataColumn("id", "ID", "text")]);

            return Task.FromResult(metadata);
        }

        public async IAsyncEnumerable<string> GetRowsAsync(
            string datasetId,
            int pageSize = 1000,
            [EnumeratorCancellation] CancellationToken cancellationToken = default,
            string? query = null)
        {
            await Task.CompletedTask;
            yield break;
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
