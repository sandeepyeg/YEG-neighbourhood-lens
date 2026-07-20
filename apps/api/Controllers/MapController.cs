using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Features;
using NetTopologySuite.Geometries;
using NetTopologySuite.IO;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Api.Controllers;

[ApiController]
[Route("api/v1/map")]
public class MapController : ControllerBase
{
    private readonly YegLensDbContext _db;
    private readonly ICacheAsideService _cache;
    private static readonly GeoJsonWriter GeoWriter = new();

    public MapController(YegLensDbContext db, ICacheAsideService cache)
    {
        _db = db;
        _cache = cache;
    }

    private void SetCacheHeader(bool fromCache) =>
        HttpContext.Response.Headers["X-YegLens-Cache"] = fromCache ? "HIT" : "MISS";

    [HttpGet("neighbourhoods")]
    public async Task<IActionResult> Neighbourhoods()
    {
        var (json, fromCache) = await _cache.GetOrCreateWithStatusAsync(
            CacheKeys.MapNeighbourhoods(),
            async ct =>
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
                    .ToListAsync(ct);

                var features = neighbourhoods.Select(n =>
                {
                    var feature = new Feature(n.geometry, new AttributesTable
                    {
                        { "id", n.id }, { "slug", n.slug }, { "name", n.name },
                        { "ward", n.ward }, { "centroidLat", n.centroidLat }, { "centroidLng", n.centroidLng }
                    });
                    return feature;
                }).ToList();

                return SerializeFeatureCollection(features);
            },
            TimeSpan.FromHours(24));

        SetCacheHeader(fromCache);
        return new ContentResult { Content = json, ContentType = "application/geo+json" };
    }

    [HttpGet("recreation")]
    public async Task<IActionResult> Recreation([FromQuery] double? minLng, [FromQuery] double? minLat,
        [FromQuery] double? maxLng, [FromQuery] double? maxLat)
    {
        var query = _db.Amenities
            .Where(a => a.Location != null && a.AmenityType == "RecreationCentre")
            .Select(a => new { a.Id, a.Name, a.AmenityType, a.Location, a.IsAccessible });

        if (minLng.HasValue && minLat.HasValue && maxLng.HasValue && maxLat.HasValue)
        {
            var bbox = BboxPolygon(minLng.Value, minLat.Value, maxLng.Value, maxLat.Value);
            query = query.Where(a => a.Location!.Intersects(bbox));
        }

        var items = await query.ToListAsync();
        var features = items.Select(a => WithLocation(PointFeature(a.Id.ToString(), a.Name, a.AmenityType), a.Location)).ToList();
        return GeoJsonResult(features);
    }

    [HttpGet("community-halls")]
    public async Task<IActionResult> CommunityHalls([FromQuery] double? minLng, [FromQuery] double? minLat,
        [FromQuery] double? maxLng, [FromQuery] double? maxLat)
    {
        var query = _db.Amenities
            .Where(a => a.Location != null && a.AmenityType == "CommunityLeagueHall")
            .Select(a => new { a.Id, a.Name, a.AmenityType, a.Location });

        if (minLng.HasValue && minLat.HasValue && maxLng.HasValue && maxLat.HasValue)
            query = query.Where(a => a.Location!.Intersects(BboxPolygon(minLng.Value, minLat.Value, maxLng.Value, maxLat.Value)));

        var items = await query.ToListAsync();
        var features = items.Select(a => WithLocation(PointFeature(a.Id.ToString(), a.Name, a.AmenityType), a.Location)).ToList();
        return GeoJsonResult(features);
    }

    [HttpGet("family-amenities")]
    public async Task<IActionResult> FamilyAmenities([FromQuery] double? minLng, [FromQuery] double? minLat,
        [FromQuery] double? maxLng, [FromQuery] double? maxLat)
    {
        var types = new[] { "SprayPark", "OutdoorPool", "SportsField", "TennisCourt" };
        var query = _db.Amenities
            .Where(a => a.Location != null && types.Contains(a.AmenityType))
            .Select(a => new { a.Id, a.Name, a.AmenityType, a.Location });

        if (minLng.HasValue && minLat.HasValue && maxLng.HasValue && maxLat.HasValue)
            query = query.Where(a => a.Location!.Intersects(BboxPolygon(minLng.Value, minLat.Value, maxLng.Value, maxLat.Value)));

        var items = await query.ToListAsync();
        var features = items.Select(a => WithLocation(PointFeature(a.Id.ToString(), a.Name, a.AmenityType), a.Location)).ToList();
        return GeoJsonResult(features);
    }

    [HttpGet("bike-routes")]
    public async Task<IActionResult> BikeRoutes([FromQuery] double? minLng, [FromQuery] double? minLat,
        [FromQuery] double? maxLng, [FromQuery] double? maxLat)
    {
        var query = _db.BikeRouteSegments
            .Where(b => b.Geometry != null)
            .Select(b => new { b.Id, b.SourceRecordId, b.RouteType, b.Status, b.Geometry });

        if (minLng.HasValue && minLat.HasValue && maxLng.HasValue && maxLat.HasValue)
            query = query.Where(b => b.Geometry!.Intersects(BboxPolygon(minLng.Value, minLat.Value, maxLng.Value, maxLat.Value)));

        var items = await query.ToListAsync();
        var features = items.Select(b =>
        {
            var feature = new Feature(b.Geometry, new AttributesTable
            {
                { "id", b.Id.ToString() }, { "routeType", b.RouteType }, { "status", b.Status }
            });
            return feature;
        }).ToList();
        return GeoJsonResult(features);
    }

    [HttpGet("trees")]
    public async Task<IActionResult> Trees([FromQuery] double? minLng, [FromQuery] double? minLat,
        [FromQuery] double? maxLng, [FromQuery] double? maxLat)
    {
        var query = _db.CityTrees
            .Where(t => t.Location != null)
            .Select(t => new { t.Id, t.CommonName, t.Species, t.Condition, t.Location });

        if (minLng.HasValue && minLat.HasValue && maxLng.HasValue && maxLat.HasValue)
            query = query.Where(t => t.Location!.Intersects(BboxPolygon(minLng.Value, minLat.Value, maxLng.Value, maxLat.Value)));

        var items = await query.Take(5000).ToListAsync();
        var features = new List<Feature>();
        foreach (var t in items)
        {
            var att = PointFeature(t.Id.ToString(), t.CommonName ?? t.Species ?? "Tree", "CityTree");
            att = With(att, a => { a.Add("species", t.Species ?? ""); a.Add("condition", t.Condition ?? ""); });
            features.Add(WithLocation(att, t.Location));
        }
        return GeoJsonResult(features);
    }

    [HttpGet("washrooms")]
    public async Task<IActionResult> Washrooms([FromQuery] double? minLng, [FromQuery] double? minLat,
        [FromQuery] double? maxLng, [FromQuery] double? maxLat)
    {
        var query = _db.Amenities
            .Where(a => a.Location != null && a.AmenityType == "PublicWashroom")
            .Select(a => new { a.Id, a.Name, a.IsAccessible, a.IsSeasonal, a.OperatingHoursJson, a.Location });

        if (minLng.HasValue && minLat.HasValue && maxLng.HasValue && maxLat.HasValue)
            query = query.Where(a => a.Location!.Intersects(BboxPolygon(minLng.Value, minLat.Value, maxLng.Value, maxLat.Value)));

        var items = await query.ToListAsync();
        var features = new List<Feature>();
        foreach (var a in items)
        {
            var att = PointFeature(a.Id.ToString(), a.Name, "PublicWashroom");
            att = With(att, attr => { attr.Add("isAccessible", a.IsAccessible); attr.Add("isSeasonal", a.IsSeasonal); });
            features.Add(WithLocation(att, a.Location));
        }
        return GeoJsonResult(features);
    }

    [HttpGet("off-leash-areas")]
    public async Task<IActionResult> OffLeashAreas([FromQuery] double? minLng, [FromQuery] double? minLat,
        [FromQuery] double? maxLng, [FromQuery] double? maxLat)
    {
        var query = _db.Amenities
            .Where(a => a.Location != null && a.AmenityType == "OffLeashArea")
            .Select(a => new { a.Id, a.Name, a.AttributesJson, a.Location });

        if (minLng.HasValue && minLat.HasValue && maxLng.HasValue && maxLat.HasValue)
            query = query.Where(a => a.Location!.Intersects(BboxPolygon(minLng.Value, minLat.Value, maxLng.Value, maxLat.Value)));

        var items = await query.ToListAsync();
        var features = items.Select(a => WithLocation(PointFeature(a.Id.ToString(), a.Name, "OffLeashArea"), a.Location)).ToList();
        return GeoJsonResult(features);
    }

    [HttpGet("live-notices")]
    public async Task<IActionResult> LiveNotices([FromQuery] double? minLng, [FromQuery] double? minLat,
        [FromQuery] double? maxLng, [FromQuery] double? maxLat)
    {
        var facilityQuery = _db.FacilityNotices
            .Where(n => n.IsActive && n.Location != null)
            .Select(n => new { n.Id, Title = n.Title, Type = n.FacilityType, n.StartUtc, n.EndUtc, n.Location });

        var trailQuery = _db.TrailAndParkNotices
            .Where(n => n.IsActive && n.Geometry != null)
            .Select(n => new { n.Id, Title = n.Title, Type = n.NoticeType, n.StartUtc, n.EndUtc, n.Geometry });

        if (minLng.HasValue && minLat.HasValue && maxLng.HasValue && maxLat.HasValue)
        {
            var bbox = BboxPolygon(minLng.Value, minLat.Value, maxLng.Value, maxLat.Value);
            facilityQuery = facilityQuery.Where(n => n.Location!.Intersects(bbox));
            trailQuery = trailQuery.Where(n => n.Geometry!.Intersects(bbox));
        }

        var facilityItems = await facilityQuery.ToListAsync();
        var trailItems = await trailQuery.ToListAsync();

        var features = new List<Feature>();
        foreach (var n in facilityItems)
        {
            var att = PointFeature(n.Id.ToString(), n.Title, n.Type);
            att = With(att, a => { a.Add("startUtc", n.StartUtc?.ToString("O") ?? ""); a.Add("endUtc", n.EndUtc?.ToString("O") ?? ""); });
            features.Add(WithLocation(att, n.Location));
        }

        features.AddRange(trailItems.Select(n =>
        {
            var feature = new Feature(n.Geometry, new AttributesTable
            {
                { "id", n.Id.ToString() }, { "title", n.Title }, { "type", n.Type },
                { "startUtc", n.StartUtc?.ToString("O") ?? "" }, { "endUtc", n.EndUtc?.ToString("O") ?? "" }
            });
            return feature;
        }));

        return GeoJsonResult(features);
    }

    private static IActionResult GeoJsonResult(List<Feature> features)
    {
        return new ContentResult { Content = SerializeFeatureCollection(features), ContentType = "application/geo+json" };
    }

    private static string SerializeFeatureCollection(List<Feature> features)
    {
        var fc = new FeatureCollection();
        foreach (var f in features) fc.Add(f);
        return GeoWriter.Write(fc);
    }

    private static AttributesTable PointFeature(string id, string name, string type)
    {
        return new AttributesTable { { "id", id }, { "name", name }, { "type", type } };
    }

    private static Feature WithLocation(AttributesTable att, Point? location)
    {
        return new Feature(location ?? Point.Empty, att);
    }

    private static AttributesTable With(AttributesTable att, Action<AttributesTable> add)
    {
        add(att);
        return att;
    }

    private static readonly GeometryFactory GeoFactory = new(new PrecisionModel(), 4326);

    private static Polygon BboxPolygon(double minLng, double minLat, double maxLng, double maxLat)
    {
        var shell = new LinearRing(new[]
        {
            new Coordinate(minLng, minLat), new Coordinate(maxLng, minLat),
            new Coordinate(maxLng, maxLat), new Coordinate(minLng, maxLat),
            new Coordinate(minLng, minLat)
        });
        return new Polygon(shell) { SRID = 4326 };
    }
}
