namespace YegLens.Domain.Entities;

public class ServiceRequestAggregate
{
    public Guid Id { get; private set; }
    public Guid NeighbourhoodId { get; private set; }
    public int Year { get; private set; }
    public int Month { get; private set; }
    public string ServiceCategory { get; private set; } = null!;
    public int RequestCount { get; private set; }
    public int ResidentialPropertyCount { get; private set; }
    public double RequestsPerThousandProperties { get; private set; }
    public DateTime CalculatedUtc { get; private set; }

    private ServiceRequestAggregate() { }

    public static ServiceRequestAggregate Create(
        Guid neighbourhoodId,
        int year,
        int month,
        string category,
        int count,
        int propertyCount)
    {
        return new ServiceRequestAggregate
        {
            Id = Guid.CreateVersion7(),
            NeighbourhoodId = neighbourhoodId,
            Year = year,
            Month = month,
            ServiceCategory = category,
            RequestCount = count,
            ResidentialPropertyCount = propertyCount,
            RequestsPerThousandProperties = propertyCount > 0 ? (double)count / propertyCount * 1000 : 0,
            CalculatedUtc = DateTime.UtcNow
        };
    }
}
