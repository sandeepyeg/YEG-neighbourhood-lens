using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YegLens.Application.Services;
using YegLens.Contracts;
using YegLens.Contracts.Comparison;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Api.Controllers;

[ApiController]
[Route("api/v1/comparisons")]
public class ComparisonController : ControllerBase
{
    private readonly YegLensDbContext _db;

    public ComparisonController(YegLensDbContext db)
    {
        _db = db;
    }

    [HttpPost]
    public async Task<IActionResult> Compare([FromBody] ComparisonRequest request)
    {
        if (request.NeighbourhoodSlugs.Count < 2 || request.NeighbourhoodSlugs.Count > 3)
            return BadRequest("Must compare 2 or 3 neighbourhoods");

        var resolvedSlugs = request.NeighbourhoodSlugs
            .Select(NeighbourhoodSlugResolver.Resolve)
            .Distinct()
            .ToList();

        if (resolvedSlugs.Count < 2 || resolvedSlugs.Count > 3)
            return BadRequest("Must compare 2 or 3 unique neighbourhoods");

        var neighbourhoods = await _db.Neighbourhoods
            .Where(n => resolvedSlugs.Contains(n.Slug))
            .ToListAsync();

        var metricEntries = await _db.NeighbourhoodCurrentMetrics
            .Where(m => neighbourhoods.Select(n => n.Id).Contains(m.NeighbourhoodId))
            .ToListAsync();

        var percentiles = await _db.NeighbourhoodPercentiles
            .Where(p => neighbourhoods.Select(n => n.Id).Contains(p.NeighbourhoodId))
            .ToListAsync();

        var assessmentEntries = await _db.PropertyAssessmentAggregates
            .Where(a => neighbourhoods.Select(n => n.Id).Contains(a.NeighbourhoodId))
            .GroupBy(a => a.NeighbourhoodId)
            .Select(g => g.OrderByDescending(a => a.AssessmentYear).First())
            .ToListAsync();

        var comparisonNeighbourhoods = neighbourhoods.Select(n => new ComparisonNeighbourhoodDto(
            n.Slug, n.Name, null)).ToList();

        var categories = new List<ComparisonCategoryDto>();

        // Housing category
        categories.Add(CreateCategory("Housing", new()
        {
            ("Median assessed value", neighbourhoods.ToDictionary(n => n.Slug,
                n => FormatCurrency(assessmentEntries.FirstOrDefault(a => a.NeighbourhoodId == n.Id)?.MedianAssessedValue))),
            ("Median year built", neighbourhoods.ToDictionary(n => n.Slug,
                n => assessmentEntries.FirstOrDefault(a => a.NeighbourhoodId == n.Id)?.MedianYearBuilt?.ToString() ?? "—")),
            ("Garage %", neighbourhoods.ToDictionary(n => n.Slug,
                n => $"{assessmentEntries.FirstOrDefault(a => a.NeighbourhoodId == n.Id)?.GaragePercentage:F0}%")),
        }));

        // Amenities category
        categories.Add(CreateCategory("Parks and Recreation", new()
        {
            ("Parks", neighbourhoods.ToDictionary(n => n.Slug,
                n => metricEntries.FirstOrDefault(m => m.NeighbourhoodId == n.Id)?.ParksCount.ToString() ?? "—")),
            ("Playgrounds", neighbourhoods.ToDictionary(n => n.Slug,
                n => metricEntries.FirstOrDefault(m => m.NeighbourhoodId == n.Id)?.PlaygroundsCount.ToString() ?? "—")),
            ("Transit stops/km²", neighbourhoods.ToDictionary(n => n.Slug,
                n => $"{metricEntries.FirstOrDefault(m => m.NeighbourhoodId == n.Id)?.TransitStopsPerSqKm:F1}")),
        }));

        // Development category
        categories.Add(CreateCategory("Development", new()
        {
            ("Building permits (12mo)", neighbourhoods.ToDictionary(n => n.Slug,
                n => metricEntries.FirstOrDefault(m => m.NeighbourhoodId == n.Id)?.BuildingPermits12Months.ToString() ?? "—")),
            ("Units added (12mo)", neighbourhoods.ToDictionary(n => n.Slug,
                n => metricEntries.FirstOrDefault(m => m.NeighbourhoodId == n.Id)?.UnitsAdded12Months.ToString() ?? "—")),
        }));

        return Ok(new ApiResponse<ComparisonResponse>(
            new ComparisonResponse(comparisonNeighbourhoods, categories),
            new ResponseMetadata(DateTime.UtcNow, new())));
    }

    private static ComparisonCategoryDto CreateCategory(string name, List<(string label, Dictionary<string, string> values)> metrics)
    {
        return new ComparisonCategoryDto(name, metrics.Select(m =>
            new ComparisonMetricDto(m.label, m.values)).ToList());
    }

    private static string FormatCurrency(decimal? value) =>
        value.HasValue ? $"${value.Value:N0}" : "—";
}
