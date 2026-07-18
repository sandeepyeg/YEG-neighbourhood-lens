using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Features;
using NetTopologySuite.IO;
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
            .Where(n => n.IsResidential && n.Geometry != null)
            .Select(n => new
            {
                id = n.Id.ToString(),
                slug = n.Slug,
                name = n.Name,
                ward = n.Ward,
                centroidLat = n.CentroidLat,
                centroidLng = n.CentroidLng,
                geometry = n.Geometry
            })
            .ToListAsync();

        var writer = new GeoJsonWriter();
        var features = neighbourhoods.Select(n =>
        {
            var feature = new Feature(n.geometry, new AttributesTable
            {
                { "id", n.id },
                { "slug", n.slug },
                { "name", n.name },
                { "ward", n.ward },
                { "centroidLat", n.centroidLat },
                { "centroidLng", n.centroidLng }
            });
            return feature;
        }).ToList();

        var featureCollection = new FeatureCollection();
        foreach (var f in features) featureCollection.Add(f);

        var geoJson = writer.Write(featureCollection);
        return Content(geoJson, "application/geo+json");
    }
}
