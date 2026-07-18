namespace YegLens.Contracts.Comparison;

public record ComparisonRequest(
    List<string> NeighbourhoodSlugs,
    Dictionary<string, int>? Priorities);

public record ComparisonResponse(
    List<ComparisonNeighbourhoodDto> Neighbourhoods,
    List<ComparisonCategoryDto> Categories);

public record ComparisonNeighbourhoodDto(
    string Slug,
    string Name,
    int? PersonalFitScore);

public record ComparisonCategoryDto(
    string Name,
    List<ComparisonMetricDto> Metrics);

public record ComparisonMetricDto(
    string Label,
    Dictionary<string, string> Values);
