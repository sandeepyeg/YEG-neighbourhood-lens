namespace YegLens.Domain.Entities;

public class NeighbourhoodPetSnapshot
{
    public Guid Id { get; private set; }
    public Guid NeighbourhoodId { get; private set; }
    public DateTime SnapshotDate { get; private set; }
    public string PetType { get; private set; } = null!;
    public int LicensedCount { get; private set; }
    public int ResidentialPropertyCount { get; private set; }
    public double LicensedPetsPerThousandProperties { get; private set; }
    public int SourceRecordCount { get; private set; }
    public DateTime ImportedUtc { get; private set; }

    private NeighbourhoodPetSnapshot() { }

    public static NeighbourhoodPetSnapshot Create(
        Guid neighbourhoodId,
        DateTime snapshotDate,
        string petType,
        int licensedCount,
        int residentialPropertyCount,
        int sourceRecordCount = 0)
    {
        double perThousand = residentialPropertyCount > 0
            ? (double)licensedCount / residentialPropertyCount * 1000
            : 0;

        return new NeighbourhoodPetSnapshot
        {
            Id = Guid.CreateVersion7(),
            NeighbourhoodId = neighbourhoodId,
            SnapshotDate = snapshotDate,
            PetType = petType,
            LicensedCount = licensedCount,
            ResidentialPropertyCount = residentialPropertyCount,
            LicensedPetsPerThousandProperties = perThousand,
            SourceRecordCount = sourceRecordCount,
            ImportedUtc = DateTime.UtcNow
        };
    }
}
