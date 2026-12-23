using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YegLens.Application.Services;
using YegLens.Contracts.Neighbourhoods;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Api.Controllers;

[ApiController]
[Route("api/v1/fit")]
public class PersonalFitController : ControllerBase
{
    private readonly YegLensDbContext _db;

    public PersonalFitController(YegLensDbContext db)
    {
        _db = db;
    }

    [HttpPost]
    public async Task<IActionResult> Calculate([FromBody] PersonalFitRequest request)
    {
        if (request.Priorities.Count == 0)
            return BadRequest("At least one priority is required");

        var resolvedSlug = NeighbourhoodSlugResolver.Resolve(request.NeighbourhoodSlug);
        var neighbourhood = await _db.Neighbourhoods
            .FirstOrDefaultAsync(n => n.Slug == resolvedSlug);
        if (neighbourhood == null)
            return NotFound();

        var percentiles = await _db.NeighbourhoodPercentiles
            .FirstOrDefaultAsync(p => p.NeighbourhoodId == neighbourhood.Id);

        if (percentiles == null)
            return Ok(new PersonalFitResponse(0, new()));

        // Map preference keys to percentile fields with lower-is-better flag
        var mapping = new Dictionary<string, (Func<NeighbourhoodPercentile, double> getter, bool lowerBetter)>
        {
            ["parks"] = (p => p.ParksPercentile, false),
            ["transit"] = (p => p.TransitStopsPerSqKmPercentile, false),
            ["newerHousing"] = (p => p.MedianYearBuiltPercentile, false),
            ["assessmentRange"] = (p => p.MedianAssessedValuePercentile, true),
            ["lowDisruption"] = (p => p.ActiveDisruptionsPercentile, true),
            ["communityAmenities"] = (p => p.PlaygroundsPercentile, false),
            ["developmentActivity"] = (p => p.BuildingPermits12MonthsPercentile, false),
            ["recreation"] = (p => p.RecreationFacilityPercentile, false),
            ["family"] = (p => p.SprayParkPercentile, false),
            ["lrtAccess"] = (p => p.TransitStopsPlusLrtPercentile, false),
            ["cyclingAccess"] = (p => p.BikeRoutePercentile, false),
            ["greenery"] = (p => p.TreeDensityPercentile, false),
            ["riverValley"] = (p => p.NaturalizedAreaPercentile, false),
            ["accessibility"] = (p => p.AccessibleAmenityPercentile, false),
            ["petFriendly"] = (p => p.OffLeashPercentile, false),
        };

        var breakdown = new List<PersonalFitBreakdownDto>();
        double totalContribution = 0;
        double totalWeight = 0;

        foreach (var (key, weight) in request.Priorities)
        {
            if (weight <= 0 || !mapping.ContainsKey(key)) continue;

            var (getter, lowerBetter) = mapping[key];
            var rawPercentile = getter(percentiles);
            var adjusted = lowerBetter ? (1 - rawPercentile) : rawPercentile;
            var contribution = adjusted * weight;

            totalContribution += contribution;
            totalWeight += weight;

            breakdown.Add(new PersonalFitBreakdownDto(
                key,
                rawPercentile * 100,
                rawPercentile,
                weight,
                contribution));
        }

        var score = totalWeight > 0
            ? (int)Math.Round(totalContribution / totalWeight * 100)
            : 0;

        return Ok(new PersonalFitResponse(score, breakdown));
    }
}
