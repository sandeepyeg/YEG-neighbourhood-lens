using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YegLens.Contracts;
using YegLens.Contracts.Neighbourhoods;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Api.Controllers;

[ApiController]
[Route("api/v1/neighbourhoods")]
public class NeighbourhoodsController : ControllerBase
{
    private readonly YegLensDbContext _db;

    public NeighbourhoodsController(YegLensDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var neighbourhoods = await _db.Neighbourhoods
            .Where(n => n.IsResidential)
            .OrderBy(n => n.Name)
            .Select(n => new NeighbourhoodListItem(
                n.Id.ToString(),
                n.CityNeighbourhoodId,
                n.Slug,
                n.Name,
                n.Ward ?? "",
                n.NeighbourhoodType ?? "Residential",
                n.IsResidential,
                n.CentroidLat,
                n.CentroidLng))
            .ToListAsync();

        return Ok(new ApiResponse<List<NeighbourhoodListItem>>(
            neighbourhoods,
            BuildMetadata()));
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string q)
    {
        if (string.IsNullOrWhiteSpace(q))
            return Ok(new SearchResult(new List<NeighbourhoodListItem>()));

        var results = await _db.Neighbourhoods
            .Where(n => n.IsResidential &&
                (EF.Functions.ILike(n.Name, $"{q}%") || EF.Functions.ILike(n.Name, $"%{q}%")))
            .OrderBy(n => n.Name)
            .Take(10)
            .Select(n => new NeighbourhoodListItem(
                n.Id.ToString(),
                n.CityNeighbourhoodId,
                n.Slug,
                n.Name,
                n.Ward ?? "",
                n.NeighbourhoodType ?? "Residential",
                n.IsResidential,
                n.CentroidLat,
                n.CentroidLng))
            .ToListAsync();

        return Ok(new ApiResponse<SearchResult>(
            new SearchResult(results),
            BuildMetadata()));
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> Detail(string slug)
    {
        var neighbourhood = await _db.Neighbourhoods
            .FirstOrDefaultAsync(n => n.Slug == slug);

        if (neighbourhood == null)
            return NotFound();

        var metrics = await _db.NeighbourhoodCurrentMetrics
            .FirstOrDefaultAsync(m => m.NeighbourhoodId == neighbourhood.Id);

        var percentiles = await _db.NeighbourhoodPercentiles
            .FirstOrDefaultAsync(p => p.NeighbourhoodId == neighbourhood.Id);

        var assessment = await _db.PropertyAssessmentAggregates
            .OrderByDescending(a => a.AssessmentYear)
            .FirstOrDefaultAsync(a => a.NeighbourhoodId == neighbourhood.Id);

        var summary = await _db.NeighbourhoodSummaries
            .OrderByDescending(s => s.MetricsVersion)
            .FirstOrDefaultAsync(s => s.NeighbourhoodId == neighbourhood.Id);

        var detail = new NeighbourhoodDetail(
            neighbourhood.Id.ToString(),
            neighbourhood.CityNeighbourhoodId,
            neighbourhood.Slug,
            neighbourhood.Name,
            neighbourhood.Ward ?? "",
            neighbourhood.NeighbourhoodType ?? "",
            neighbourhood.IsResidential,
            neighbourhood.Description ?? "",
            neighbourhood.AreaSqKm,
            MapHousing(assessment),
            MapAmenities(metrics),
            MapDevelopment(metrics),
            new NeighbourhoodDisruptionsDto(new List<DisruptionItemDto>()),
            new NeighbourhoodServiceRequestsDto(new List<ServiceRequestTrendDto>()),
            MapPercentiles(percentiles),
            MapSummary(summary));

        return Ok(new ApiResponse<NeighbourhoodDetail>(detail, BuildMetadata()));
    }

    [HttpGet("{slug}/overview")]
    public async Task<IActionResult> Overview(string slug)
    {
        var neighbourhood = await _db.Neighbourhoods
            .FirstOrDefaultAsync(n => n.Slug == slug);

        if (neighbourhood == null)
            return NotFound();

        var metrics = await _db.NeighbourhoodCurrentMetrics
            .FirstOrDefaultAsync(m => m.NeighbourhoodId == neighbourhood.Id);

        return Ok(new ApiResponse<object>(
            new
            {
                neighbourhood.Id,
                neighbourhood.CityNeighbourhoodId,
                neighbourhood.Slug,
                neighbourhood.Name,
                neighbourhood.Ward,
                Parks = metrics?.ParksCount ?? 0,
                Playgrounds = metrics?.PlaygroundsCount ?? 0,
                TransitStopsPerSqKm = metrics?.TransitStopsPerSqKm ?? 0
            },
            BuildMetadata()));
    }

    private static NeighbourhoodHousingDto MapHousing(PropertyAssessmentAggregate? a)
    {
        if (a == null)
            return new NeighbourhoodHousingDto(0, 0, 0, null, null, null, null, null, 0, 0, new());

        return new NeighbourhoodHousingDto(
            a.MedianAssessedValue,
            a.LowerQuartileAssessedValue,
            a.UpperQuartileAssessedValue,
            a.MedianYearBuilt,
            a.GaragePercentage,
            a.SingleDetachedPercentage,
            a.RowHousePercentage,
            a.ApartmentPercentage,
            a.ResidentialPropertyCount,
            a.AssessmentYear,
            new List<AssessmentTrendPointDto>());
    }

    private static NeighbourhoodAmenitiesDto MapAmenities(NeighbourhoodCurrentMetric? m)
    {
        if (m == null)
            return new NeighbourhoodAmenitiesDto(0, 0, 0, 0, 0, 0, 0, 0, 0, null);

        return new NeighbourhoodAmenitiesDto(
            m.ParksCount, m.PlaygroundsCount, m.AccessiblePlaygroundsCount,
            m.LibrariesCount, m.LibrariesNearbyCount,
            m.SchoolsCount, m.SchoolsNearbyCount,
            m.TransitStopsCount, m.TransitStopsPerSqKm, m.NearestLibraryKm);
    }

    private static NeighbourhoodDevelopmentDto MapDevelopment(NeighbourhoodCurrentMetric? m)
    {
        if (m == null)
            return new NeighbourhoodDevelopmentDto(0, 0, 0, 0, "stable", new());

        return new NeighbourhoodDevelopmentDto(
            m.BuildingPermits12Months, 0, m.DevelopmentPermits12Months,
            m.UnitsAdded12Months, "stable", new List<string>());
    }

    private static NeighbourhoodPercentileDto MapPercentiles(NeighbourhoodPercentile? p)
    {
        if (p == null)
            return new NeighbourhoodPercentileDto(0, 0, 0, 0, 0, 0, 0, 0);

        return new NeighbourhoodPercentileDto(
            p.ParksPercentile, p.PlaygroundsPercentile, p.AccessiblePlaygroundsPercentile,
            p.TransitStopsPerSqKmPercentile, p.MedianAssessedValuePercentile,
            p.MedianYearBuiltPercentile, p.BuildingPermits12MonthsPercentile,
            p.ActiveDisruptionsPercentile);
    }

    private static NeighbourhoodSummaryDto? MapSummary(NeighbourhoodSummary? s)
    {
        if (s == null) return null;
        return new NeighbourhoodSummaryDto(
            s.Overview,
            SplitList(s.Strengths),
            SplitList(s.Tradeoffs),
            SplitList(s.RecentChanges),
            SplitList(s.VerificationItems),
            s.DataLimitations,
            s.IsAiGenerated);
    }

    private static List<string> SplitList(string input) =>
        string.IsNullOrWhiteSpace(input) ? new() : input.Split("|||").ToList();

    private static ResponseMetadata BuildMetadata() => new(
        DateTime.UtcNow,
        new List<SourceInfoDto>());

    private async Task<ResponseMetadata> BuildMetadataFromDb()
    {
        var sources = await _db.DataSources
            .Select(d => new SourceInfoDto(
                d.DisplayName,
                d.SocrataDatasetId,
                d.LastSourceModifiedUtc ?? DateTime.MinValue,
                d.LastSuccessfulImportUtc ?? DateTime.MinValue))
            .ToListAsync();

        return new ResponseMetadata(DateTime.UtcNow, sources);
    }
}
