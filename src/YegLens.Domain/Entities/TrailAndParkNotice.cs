using NetTopologySuite.Geometries;

namespace YegLens.Domain.Entities;

public class TrailAndParkNotice
{
    public Guid Id { get; private set; }
    public string SourceRecordId { get; private set; } = null!;
    public string NoticeType { get; private set; } = null!;
    public string Title { get; private set; } = null!;
    public string? Description { get; private set; }
    public DateTime? StartUtc { get; private set; }
    public DateTime? EndUtc { get; private set; }
    public Geometry? Geometry { get; private set; }
    public Guid? NeighbourhoodId { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime? SourceUpdatedUtc { get; private set; }
    public DateTime ImportedUtc { get; private set; }

    private TrailAndParkNotice() { }

    public static TrailAndParkNotice Create(
        string sourceRecordId,
        string noticeType,
        string title,
        string? description = null,
        DateTime? startUtc = null,
        DateTime? endUtc = null,
        Geometry? geometry = null,
        Guid? neighbourhoodId = null,
        bool isActive = true,
        DateTime? sourceUpdatedUtc = null)
    {
        return new TrailAndParkNotice
        {
            Id = Guid.CreateVersion7(),
            SourceRecordId = sourceRecordId,
            NoticeType = noticeType,
            Title = title,
            Description = description,
            StartUtc = startUtc,
            EndUtc = endUtc,
            Geometry = geometry,
            NeighbourhoodId = neighbourhoodId,
            IsActive = isActive,
            SourceUpdatedUtc = sourceUpdatedUtc,
            ImportedUtc = DateTime.UtcNow
        };
    }
}
