using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Api.Controllers;

[ApiController]
[Route("api/v1/map")]
public class MapController : ControllerBase
{
    private readonly YegLensDbContext _db;

    public MapController(YegLensDbContext db)
    {
        _db = db;
    }

    [HttpGet("neighbourhoods")]
    public async Task<IActionResult> Neighbourhoods()
    {
        var neighbourhoods = await _db.Neighbourhoods
            .Where(n => n.IsResidential)
            .Select(n => new
            {
                id = n.Id.ToString(),
                slug = n.Slug,
                name = n.Name,
                ward = n.Ward,
                centroidLat = n.CentroidLat,
                centroidLng = n.CentroidLng
            })
            .ToListAsync();

        return Ok(new { type = "FeatureCollection", features = neighbourhoods.Select(n => new { type = "Feature", properties = n }).ToList() });
    }
}
