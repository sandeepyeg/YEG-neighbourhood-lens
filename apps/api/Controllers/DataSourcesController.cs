using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YegLens.Application.Interfaces;
using YegLens.Contracts;
using YegLens.Domain.Events;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Api.Controllers;

[ApiController]
[Route("api/v1/data-sources")]
public class DataSourcesController : ControllerBase
{
    private readonly YegLensDbContext _db;
    private readonly ICacheAsideService _cache;
    private readonly IMessageBus _messageBus;
    private readonly ILogger<DataSourcesController> _logger;

    public DataSourcesController(
        YegLensDbContext db,
        ICacheAsideService cache,
        IMessageBus messageBus,
        ILogger<DataSourcesController> logger)
    {
        _db = db;
        _cache = cache;
        _messageBus = messageBus;
        _logger = logger;
    }

    private void SetCacheHeader(bool fromCache) =>
        HttpContext.Response.Headers["X-YegLens-Cache"] = fromCache ? "HIT" : "MISS";

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var (result, fromCache) = await _cache.GetOrCreateWithStatusAsync(
            CacheKeys.DataSourcesList(),
            async ct =>
            {
                var sources = await _db.DataSources
                    .OrderBy(d => d.Category)
                    .ThenBy(d => d.DisplayName)
                    .Select(d => new DataSourceDto(
                        d.Key,
                        d.DisplayName,
                        d.SocrataDatasetId,
                        d.Category,
                        d.SourceUrl,
                        d.Status.ToString(),
                        d.LastSourceModifiedUtc,
                        d.LastSuccessfulImportUtc,
                        d.ImportedRecordCount))
                    .ToListAsync(ct);

                return new ApiResponse<List<DataSourceDto>>(sources,
                    new ResponseMetadata(DateTime.UtcNow, new()));
            },
            TimeSpan.FromMinutes(2));

        SetCacheHeader(fromCache);
        return Ok(result);
    }

    [HttpGet("freshness")]
    public async Task<IActionResult> Freshness()
    {
        var (result, fromCache) = await _cache.GetOrCreateWithStatusAsync(
            CacheKeys.DataFreshness(),
            async ct =>
            {
                var freshness = await _db.DataSources
                    .Select(d => new
                    {
                        d.Key,
                        d.DisplayName,
                        d.LastSourceModifiedUtc,
                        d.LastSuccessfulImportUtc,
                        d.Status
                    })
                    .ToListAsync(ct);

                return new ApiResponse<object>(freshness,
                    new ResponseMetadata(DateTime.UtcNow, new()));
            },
            TimeSpan.FromMinutes(2));

        SetCacheHeader(fromCache);
        return Ok(result);
    }

    [HttpPost("{key}/import")]
    public async Task<IActionResult> ImportDataset(string key, CancellationToken cancellationToken)
    {
        var exists = await _db.DataSources
            .AnyAsync(d => d.Key == key && d.Enabled, cancellationToken);

        if (!exists)
            return NotFound(new { error = $"Dataset '{key}' not found or disabled" });

        var correlationId = Guid.CreateVersion7();
        await _messageBus.PublishAsync(
            new ImportDatasetRequested(key, Guid.Empty, DateTime.UtcNow, correlationId),
            cancellationToken);

        _logger.LogInformation("Import requested for {Key}, correlation {CorrelationId}", key, correlationId);

        return Accepted(new ApiResponse<object>(
            new { status = "Accepted", correlationId },
            new ResponseMetadata(DateTime.UtcNow, new())));
    }

    [HttpPost("import-all")]
    public async Task<IActionResult> ImportAll(CancellationToken cancellationToken)
    {
        var correlationId = Guid.CreateVersion7();
        await _messageBus.PublishAsync(
            new ImportAllDatasetsRequested(Guid.Empty, DateTime.UtcNow, correlationId),
            cancellationToken);

        _logger.LogInformation("Import-all requested, correlation {CorrelationId}", correlationId);

        return Accepted(new ApiResponse<object>(
            new { status = "Accepted", correlationId },
            new ResponseMetadata(DateTime.UtcNow, new())));
    }

    [HttpPost("rebuild-aggregates")]
    public async Task<IActionResult> RebuildAggregates(CancellationToken cancellationToken)
    {
        var correlationId = Guid.CreateVersion7();
        await _messageBus.PublishAsync(
            new AggregationRebuildRequested(true, DateTime.UtcNow, correlationId),
            cancellationToken);

        _logger.LogInformation("Aggregation rebuild requested, correlation {CorrelationId}", correlationId);

        return Accepted(new ApiResponse<object>(
            new { status = "Accepted", correlationId },
            new ResponseMetadata(DateTime.UtcNow, new())));
    }
}
