using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YegLens.Contracts;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Api.Controllers;

[ApiController]
[Route("api/v1/data-sources")]
public class DataSourcesController : ControllerBase
{
    private readonly YegLensDbContext _db;

    public DataSourcesController(YegLensDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> List()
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
            .ToListAsync();

        return Ok(new ApiResponse<List<DataSourceDto>>(sources,
            new ResponseMetadata(DateTime.UtcNow, new())));
    }

    [HttpGet("freshness")]
    public async Task<IActionResult> Freshness()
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
            .ToListAsync();

        return Ok(new ApiResponse<object>(freshness,
            new ResponseMetadata(DateTime.UtcNow, new())));
    }
}
