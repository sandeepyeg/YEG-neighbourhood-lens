namespace YegLens.Domain.Entities;

public class DogBreedSnapshot
{
    public Guid Id { get; private set; }
    public DateTime SnapshotDate { get; private set; }
    public string BreedName { get; private set; } = null!;
    public int LicensedCount { get; private set; }
    public string GeographicLevel { get; private set; } = "City";
    public string GeographicValue { get; private set; } = "Edmonton";
    public DateTime ImportedUtc { get; private set; }

    private DogBreedSnapshot() { }

    public static DogBreedSnapshot Create(
        DateTime snapshotDate,
        string breedName,
        int licensedCount,
        string geographicLevel = "City",
        string geographicValue = "Edmonton")
    {
        return new DogBreedSnapshot
        {
            Id = Guid.CreateVersion7(),
            SnapshotDate = snapshotDate,
            BreedName = breedName,
            LicensedCount = licensedCount,
            GeographicLevel = geographicLevel,
            GeographicValue = geographicValue,
            ImportedUtc = DateTime.UtcNow
        };
    }
}
