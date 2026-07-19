namespace YegLens.Domain.Entities;

public class NeighbourhoodSummary
{
    public Guid Id { get; private set; }
    public Guid NeighbourhoodId { get; private set; }
    public int MetricsVersion { get; private set; }
    public string? PromptVersion { get; private set; }
    public string? ModelName { get; private set; }
    public string Overview { get; private set; } = null!;
    public string Strengths { get; private set; } = null!;
    public string Tradeoffs { get; private set; } = null!;
    public string RecentChanges { get; private set; } = null!;
    public string VerificationItems { get; private set; } = null!;
    public string DataLimitations { get; private set; } = null!;
    public bool IsAiGenerated { get; private set; }
    public DateTime GeneratedUtc { get; private set; }

    private NeighbourhoodSummary() { }

    public static NeighbourhoodSummary Create(
        Guid neighbourhoodId,
        int metricsVersion,
        string overview,
        string strengths,
        string tradeoffs,
        string recentChanges,
        string verificationItems,
        string dataLimitations,
        bool isAiGenerated)
    {
        return new NeighbourhoodSummary
        {
            Id = Guid.CreateVersion7(),
            NeighbourhoodId = neighbourhoodId,
            MetricsVersion = metricsVersion,
            Overview = overview,
            Strengths = strengths,
            Tradeoffs = tradeoffs,
            RecentChanges = recentChanges,
            VerificationItems = verificationItems,
            DataLimitations = dataLimitations,
            IsAiGenerated = isAiGenerated,
            GeneratedUtc = DateTime.UtcNow
        };
    }

    public static NeighbourhoodSummary CreateDeterministic(
        Guid neighbourhoodId,
        int metricsVersion,
        string overview,
        string strengths,
        string tradeoffs,
        string recentChanges,
        string verificationItems,
        string dataLimitations) =>
        Create(
            neighbourhoodId,
            metricsVersion,
            overview,
            strengths,
            tradeoffs,
            recentChanges,
            verificationItems,
            dataLimitations,
            isAiGenerated: false);
}
