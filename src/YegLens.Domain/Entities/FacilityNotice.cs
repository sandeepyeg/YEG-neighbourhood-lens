using NetTopologySuite.Geometries;

namespace YegLens.Domain.Entities;

public class FacilityNotice
{
    public Guid Id { get; private set; }
    public string SourceRecordId { get; private set; } = null!;
    public string FacilityName { get; private set; } = null!;
    public string FacilityType { get; private set; } = null!;
    public string NoticeType { get; private set; } = null!;
    public string Title { get; private set; } = null!;
    public string? Description { get; private set; }
    public DateTime? StartUtc { get; private set; }
    public DateTime? EndUtc { get; private set; }
    public bool IsActive { get; private set; }
    public Point? Location { get; private set; }
    public Guid? NeighbourhoodId { get; private set; }
    public DateTime? SourceUpdatedUtc { get; private set; }
    public DateTime ImportedUtc { get; private set; }

    private FacilityNotice() { }

    public static FacilityNotice Create(
        string sourceRecordId,
        string facilityName,
        string facilityType,
        string noticeType,
        string title,
        string? description = null,
        DateTime? startUtc = null,
        DateTime? endUtc = null,
        bool isActive = true,
        Point? location = null,
        Guid? neighbourhoodId = null,
        DateTime? sourceUpdatedUtc = null)
    {
        return new FacilityNotice
        {
            Id = Guid.CreateVersion7(),
            SourceRecordId = sourceRecordId,
            FacilityName = facilityName,
            FacilityType = facilityType,
            NoticeType = noticeType,
            Title = title,
            Description = description,
            StartUtc = startUtc,
            EndUtc = endUtc,
            IsActive = isActive,
            Location = location,
            NeighbourhoodId = neighbourhoodId,
            SourceUpdatedUtc = sourceUpdatedUtc,
            ImportedUtc = DateTime.UtcNow
        };
    }
}
