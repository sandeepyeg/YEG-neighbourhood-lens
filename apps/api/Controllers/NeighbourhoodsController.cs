using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YegLens.Application.Interfaces;
using YegLens.Application.Services;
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
    private readonly ICacheAsideService _cache;

    public NeighbourhoodsController(YegLensDbContext db, ICacheAsideService cache)
    {
        _db = db;
        _cache = cache;
    }

    private void SetCacheHeader(bool fromCache) =>
        HttpContext.Response.Headers["X-YegLens-Cache"] = fromCache ? "HIT" : "MISS";

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var (result, fromCache) = await _cache.GetOrCreateWithStatusAsync(
            CacheKeys.NeighbourhoodList(),
            async ct =>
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
                    .ToListAsync(ct);

                return new ApiResponse<List<NeighbourhoodListItem>>(
                    neighbourhoods,
                    BuildMetadata());
            },
            TimeSpan.FromHours(6));

        SetCacheHeader(fromCache);
        return Ok(result);
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string q)
    {
        if (string.IsNullOrWhiteSpace(q))
            return Ok(new SearchResult(new List<NeighbourhoodListItem>()));

        var aliasTarget = NeighbourhoodSlugResolver.ResolveAlias(q);

        var (result, fromCache) = await _cache.GetOrCreateWithStatusAsync(
            CacheKeys.NeighbourhoodSearch(q),
            async ct =>
            {
                var results = await _db.Neighbourhoods
                    .Where(n => n.IsResidential &&
                        (EF.Functions.ILike(n.Name, $"{q}%") ||
                         EF.Functions.ILike(n.Name, $"%{q}%") ||
                         (aliasTarget != null && n.Slug == aliasTarget)))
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
                    .ToListAsync(ct);

                return new ApiResponse<SearchResult>(
                    new SearchResult(results),
                    BuildMetadata());
            },
            TimeSpan.FromMinutes(30));

        SetCacheHeader(fromCache);
        return Ok(result);
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> Detail(string slug)
    {
        var canonicalSlug = NeighbourhoodSlugResolver.Resolve(slug);
        var (result, fromCache) = await _cache.GetOrCreateWithStatusAsync(
            CacheKeys.NeighbourhoodDetail(canonicalSlug),
            ct => BuildDetailResponseAsync(canonicalSlug, ct),
            TimeSpan.FromHours(4));

        if (result == null)
            return NotFound();

        SetCacheHeader(fromCache);
        return Ok(result);
    }

    private async Task<ApiResponse<NeighbourhoodDetail>?> BuildDetailResponseAsync(string slug, CancellationToken ct)
    {
        var neighbourhood = await GetNeighbourhood(slug, ct);

        if (neighbourhood == null)
            return null;

        var metrics = await _db.NeighbourhoodCurrentMetrics
            .FirstOrDefaultAsync(m => m.NeighbourhoodId == neighbourhood.Id, ct);

        var percentiles = await _db.NeighbourhoodPercentiles
            .FirstOrDefaultAsync(p => p.NeighbourhoodId == neighbourhood.Id, ct);

        var assessments = await _db.PropertyAssessmentAggregates
            .Where(a => a.NeighbourhoodId == neighbourhood.Id)
            .OrderBy(a => a.AssessmentYear)
            .ToListAsync(ct);

        var summary = await _db.NeighbourhoodSummaries
            .OrderByDescending(s => s.MetricsVersion)
            .FirstOrDefaultAsync(s => s.NeighbourhoodId == neighbourhood.Id, ct);

        var allServiceRequestRows = await _db.ServiceRequestAggregates
            .AsNoTracking()
            .ToListAsync(ct);
        var cityAverageByCategory = allServiceRequestRows
            .GroupBy(sr => NormalizeServiceCategory(sr.ServiceCategory))
            .ToDictionary(
                g => g.Key,
                g =>
                {
                    var propertyCountByNeighbourhood = g
                        .GroupBy(sr => sr.NeighbourhoodId)
                        .Sum(neighbourhoodRows => neighbourhoodRows.Max(sr => sr.ResidentialPropertyCount));
                    return propertyCountByNeighbourhood > 0
                        ? Math.Round((double)g.Sum(sr => sr.RequestCount) / propertyCountByNeighbourhood * 1000, 1)
                        : 0;
                });

        var serviceRequests = allServiceRequestRows
            .Where(sr => sr.NeighbourhoodId == neighbourhood.Id)
            .GroupBy(sr => NormalizeServiceCategory(sr.ServiceCategory))
            .Select(g => new
            {
                Category = g.Key,
                TotalCount = g.Sum(sr => sr.RequestCount),
                RequestsPerThousand = g.Max(sr => sr.ResidentialPropertyCount) > 0
                    ? (double)g.Sum(sr => sr.RequestCount) / g.Max(sr => sr.ResidentialPropertyCount) * 1000
                    : 0
            })
            .OrderByDescending(x => x.TotalCount)
            .Take(5)
            .Select(x => new ServiceRequestTrendDto(
                x.Category, x.TotalCount,
                Math.Round(x.RequestsPerThousand, 1),
                cityAverageByCategory.GetValueOrDefault(x.Category)))
            .ToList();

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
            MapHousing(assessments),
            MapAmenities(metrics),
            MapDevelopment(metrics),
            MapDisruptions(metrics),
            new NeighbourhoodServiceRequestsDto(serviceRequests),
            MapPercentiles(percentiles),
            MapSummary(summary),
            Recreation: MapRecreation(metrics),
            Community: MapCommunity(metrics),
            FamilyAmenities: MapFamilyAmenities(metrics),
            Transit: MapTransitDetail(metrics),
            Cycling: MapCycling(metrics),
            GreenSpace: MapGreenSpace(metrics),
            Accessibility: MapAccessibility(metrics),
            Winter: MapWinter(metrics),
            Pets: MapPets(metrics));

        return new ApiResponse<NeighbourhoodDetail>(detail, await BuildMetadataFromDb());
    }

    [HttpGet("{slug}/overview")]
    public async Task<IActionResult> Overview(string slug)
    {
        var neighbourhood = await GetNeighbourhood(slug);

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

    [HttpGet("{slug}/recreation")]
    public async Task<IActionResult> Recreation(string slug)
    {
        var neighbourhood = await GetNeighbourhood(slug);
        if (neighbourhood == null) return NotFound();

        var metrics = await _db.NeighbourhoodCurrentMetrics
            .FirstOrDefaultAsync(m => m.NeighbourhoodId == neighbourhood.Id);

        var facilities = await _db.Amenities
            .Where(a => a.NeighbourhoodId == neighbourhood.Id && a.AmenityType == "RecreationCentre")
            .Select(a => new AmenityItemDto(a.Name, a.AmenityType, a.Address, null, a.IsAccessible))
            .ToListAsync();

        return Ok(new ApiResponse<RecreationDto>(
            new RecreationDto(metrics?.RecreationFacilityCount ?? 0, metrics?.NearestRecreationFacilityMetres, facilities),
            await BuildMetadataFromDb()));
    }

    [HttpGet("{slug}/community")]
    public async Task<IActionResult> Community(string slug)
    {
        var neighbourhood = await GetNeighbourhood(slug);
        if (neighbourhood == null) return NotFound();

        var metrics = await _db.NeighbourhoodCurrentMetrics
            .FirstOrDefaultAsync(m => m.NeighbourhoodId == neighbourhood.Id);

        return Ok(new ApiResponse<CommunityDto>(
            MapCommunity(metrics) ?? new CommunityDto(0, null),
            await BuildMetadataFromDb()));
    }

    [HttpGet("{slug}/family-amenities")]
    public async Task<IActionResult> FamilyAmenities(string slug)
    {
        var neighbourhood = await GetNeighbourhood(slug);
        if (neighbourhood == null) return NotFound();

        var metrics = await _db.NeighbourhoodCurrentMetrics
            .FirstOrDefaultAsync(m => m.NeighbourhoodId == neighbourhood.Id);

        return Ok(new ApiResponse<FamilyAmenitiesDto>(
            MapFamilyAmenities(metrics) ?? new FamilyAmenitiesDto(0, 0, 0, 0, null),
            await BuildMetadataFromDb()));
    }

    [HttpGet("{slug}/transit")]
    public async Task<IActionResult> Transit(string slug)
    {
        var neighbourhood = await GetNeighbourhood(slug);
        if (neighbourhood == null) return NotFound();

        var metrics = await _db.NeighbourhoodCurrentMetrics
            .FirstOrDefaultAsync(m => m.NeighbourhoodId == neighbourhood.Id);

        return Ok(new ApiResponse<TransitDetailDto>(
            MapTransitDetail(metrics) ?? new TransitDetailDto(0, null, 0, 0, null),
            await BuildMetadataFromDb()));
    }

    [HttpGet("{slug}/cycling")]
    public async Task<IActionResult> Cycling(string slug)
    {
        var neighbourhood = await GetNeighbourhood(slug);
        if (neighbourhood == null) return NotFound();

        var metrics = await _db.NeighbourhoodCurrentMetrics
            .FirstOrDefaultAsync(m => m.NeighbourhoodId == neighbourhood.Id);

        return Ok(new ApiResponse<CyclingDto>(
            MapCycling(metrics) ?? new CyclingDto(0, null, "No data available"),
            await BuildMetadataFromDb()));
    }

    [HttpGet("{slug}/green-space")]
    public async Task<IActionResult> GreenSpace(string slug)
    {
        var neighbourhood = await GetNeighbourhood(slug);
        if (neighbourhood == null) return NotFound();

        var metrics = await _db.NeighbourhoodCurrentMetrics
            .FirstOrDefaultAsync(m => m.NeighbourhoodId == neighbourhood.Id);

        return Ok(new ApiResponse<GreenSpaceDto>(
            MapGreenSpace(metrics) ?? new GreenSpaceDto(0, 0, 0, "No data available."),
            await BuildMetadataFromDb()));
    }

    [HttpGet("{slug}/accessibility")]
    public async Task<IActionResult> Accessibility(string slug)
    {
        var neighbourhood = await GetNeighbourhood(slug);
        if (neighbourhood == null) return NotFound();

        var metrics = await _db.NeighbourhoodCurrentMetrics
            .FirstOrDefaultAsync(m => m.NeighbourhoodId == neighbourhood.Id);

        return Ok(new ApiResponse<AccessibilityDto>(
            MapAccessibility(metrics) ?? new AccessibilityDto(0, 0, 0, null),
            await BuildMetadataFromDb()));
    }

    [HttpGet("{slug}/winter")]
    public async Task<IActionResult> Winter(string slug)
    {
        var neighbourhood = await GetNeighbourhood(slug);
        if (neighbourhood == null) return NotFound();

        var metrics = await _db.NeighbourhoodCurrentMetrics
            .FirstOrDefaultAsync(m => m.NeighbourhoodId == neighbourhood.Id);

        var dto = MapWinter(metrics);
        if (dto == null)
            return Ok(new ApiResponse<WinterDto>(new WinterDto(0, "No active winter operations", null),
                await BuildMetadataFromDb()));

        return Ok(new ApiResponse<WinterDto>(dto, await BuildMetadataFromDb()));
    }

    [HttpGet("{slug}/pets")]
    public async Task<IActionResult> Pets(string slug)
    {
        var neighbourhood = await GetNeighbourhood(slug);
        if (neighbourhood == null) return NotFound();

        var metrics = await _db.NeighbourhoodCurrentMetrics
            .FirstOrDefaultAsync(m => m.NeighbourhoodId == neighbourhood.Id);

        return Ok(new ApiResponse<PetsDto>(
            MapPets(metrics) ?? new PetsDto(0, 0, 0, 0, 0, null),
            await BuildMetadataFromDb()));
    }

    private async Task<Neighbourhood?> GetNeighbourhood(string slug, CancellationToken ct = default)
    {
        var resolvedSlug = NeighbourhoodSlugResolver.Resolve(slug);
        return await _db.Neighbourhoods.FirstOrDefaultAsync(n => n.Slug == resolvedSlug, ct);
    }

    private static NeighbourhoodHousingDto MapHousing(List<PropertyAssessmentAggregate> list)
    {
        var valueSource = list
            .OrderByDescending(x => x.AssessmentYear)
            .FirstOrDefault(x => x.MedianAssessedValue > 0);

        if (valueSource == null)
            return new NeighbourhoodHousingDto(0, 0, 0, null, null, null, null, null, 0, 0, new());

        var medianYearBuilt = LatestValue(list, x => x.MedianYearBuilt);
        var garagePercentage = LatestValue(list, x => x.GaragePercentage);
        var singleDetachedPercentage = LatestValue(list, x => x.SingleDetachedPercentage);
        var rowHousePercentage = LatestValue(list, x => x.RowHousePercentage);
        var apartmentPercentage = LatestValue(list, x => x.ApartmentPercentage);

        return new NeighbourhoodHousingDto(
            valueSource.MedianAssessedValue,
            valueSource.LowerQuartileAssessedValue,
            valueSource.UpperQuartileAssessedValue,
            medianYearBuilt,
            garagePercentage,
            singleDetachedPercentage,
            rowHousePercentage,
            apartmentPercentage,
            valueSource.ResidentialPropertyCount,
            valueSource.AssessmentYear,
            list.Select(x => new AssessmentTrendPointDto(x.AssessmentYear, x.MedianAssessedValue)).ToList());
    }

    private static T? LatestValue<T>(List<PropertyAssessmentAggregate> list, Func<PropertyAssessmentAggregate, T?> selector)
        where T : struct
    {
        return list
            .OrderByDescending(x => x.AssessmentYear)
            .Select(selector)
            .FirstOrDefault(value => value.HasValue);
    }

    private static NeighbourhoodDisruptionsDto MapDisruptions(NeighbourhoodCurrentMetric? m)
    {
        if (m == null || m.ActiveDisruptionCount == 0)
            return new NeighbourhoodDisruptionsDto(new());

        return new NeighbourhoodDisruptionsDto(new List<DisruptionItemDto>
        {
            new DisruptionItemDto("active-count", "Active Disruptions",
                $"{m.ActiveDisruptionCount} active near this neighbourhood",
                "Multiple", "Various", DateTime.UtcNow.AddDays(-7), null, "Active")
        });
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
            p.ActiveDisruptionsPercentile,
            p.RecreationFacilityPercentile, p.SprayParkPercentile,
            p.SportsFieldPercentile, p.TransitStopsPlusLrtPercentile,
            p.BikeRoutePercentile, p.TreeDensityPercentile,
            p.NaturalizedAreaPercentile, p.OffLeashPercentile,
            p.AccessibleAmenityPercentile);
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
        string.IsNullOrWhiteSpace(input)
            ? new()
            : input.Split("|||")
                .Where(value => !ContainsUnknownNumericFact(value))
                .ToList();

    private static bool ContainsUnknownNumericFact(string value) =>
        value.Contains("year 0", StringComparison.OrdinalIgnoreCase) ||
        value.Contains("$0", StringComparison.OrdinalIgnoreCase);

    private static string NormalizeServiceCategory(string category) =>
        string.Join(" ", category.Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static RecreationDto? MapRecreation(NeighbourhoodCurrentMetric? m)
    {
        if (m == null) return null;
        return new RecreationDto(m.RecreationFacilityCount, m.NearestRecreationFacilityMetres, new());
    }

    private static CommunityDto? MapCommunity(NeighbourhoodCurrentMetric? m)
    {
        if (m == null) return null;
        return new CommunityDto(m.CommunityHallCount, m.NearestCommunityHallMetres);
    }

    private static FamilyAmenitiesDto? MapFamilyAmenities(NeighbourhoodCurrentMetric? m)
    {
        if (m == null) return null;
        return new FamilyAmenitiesDto(m.SprayParkCount, m.OutdoorPoolCount, m.SportsFieldCount,
            m.TennisCourtCount, null);
    }

    private static TransitDetailDto? MapTransitDetail(NeighbourhoodCurrentMetric? m)
    {
        if (m == null) return null;
        return new TransitDetailDto(m.LrtStationCount, m.NearestLrtStationMetres,
            m.TransitStopsCount, m.TransitRoutesNearby, null);
    }

    private static CyclingDto? MapCycling(NeighbourhoodCurrentMetric? m)
    {
        if (m == null) return null;
        return new CyclingDto(m.BikeRouteLengthKm, m.NearestBikeRouteMetres, "Available");
    }

    private static GreenSpaceDto? MapGreenSpace(NeighbourhoodCurrentMetric? m)
    {
        if (m == null) return null;
        return new GreenSpaceDto(m.TreeCount, m.TreesPerSquareKm, m.NaturalizedAreaPercentage,
            "Tree count is limited to City-maintained trees only and does not include all trees or privately owned trees.");
    }

    private static AccessibilityDto? MapAccessibility(NeighbourhoodCurrentMetric? m)
    {
        if (m == null) return null;
        return new AccessibilityDto(m.AccessiblePlaygroundsCount, m.AccessibleAmenityCount,
            m.PublicWashroomCount, null);
    }

    private static WinterDto? MapWinter(NeighbourhoodCurrentMetric? m)
    {
        if (m == null || m.ActiveSnowRouteCount == 0) return null;
        return new WinterDto(m.ActiveSnowRouteCount, null, null);
    }

    private static PetsDto? MapPets(NeighbourhoodCurrentMetric? m)
    {
        if (m == null) return null;
        return new PetsDto(m.LicensedDogCount, m.LicensedCatCount,
            m.LicensedDogsPerThousandProperties, m.LicensedCatsPerThousandProperties,
            m.OffLeashAreaCount, m.NearestOffLeashAreaMetres);
    }

    private static ResponseMetadata BuildMetadata() => new(
        DateTime.UtcNow,
        new List<SourceInfoDto>());

    private async Task<ResponseMetadata> BuildMetadataFromDb()
    {
        var detailDatasetIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "65fr-66s6",
            "q7d6-ambg",
            "qi6a-xuwt",
            "gdd9-eqv9",
            "9nqb-w48x",
            "jn25-zspi",
            "bubb-yjc9",
            "fhxi-cnhe",
            "996c-239n",
            "24uj-dj8v",
            "2ccn-pwtu",
            "k4tx-5k8p",
            "q7ua-agfg",
            "nz3t-vyg3",
            "kaps-rk7z",
            "jyra-si4k",
            "my5s-s4eh",
            "gngq-scch",
            "h5ce-uubp",
            "eecg-fc54",
            "ct88-r8tk",
            "fw8s-c5qn",
            "5squ-mg4w",
        };

        var sources = await _db.DataSources
            .Where(d => d.Status == DataSourceStatus.Active && d.LastSuccessfulImportUtc.HasValue)
            .Where(d => detailDatasetIds.Contains(d.SocrataDatasetId))
            .Select(d => new SourceInfoDto(
                d.DisplayName,
                d.SocrataDatasetId,
                d.LastSourceModifiedUtc ?? d.LastSuccessfulImportUtc!.Value,
                d.LastSuccessfulImportUtc!.Value))
            .ToListAsync();

        return new ResponseMetadata(DateTime.UtcNow, sources);
    }
}
