namespace YegLens.Domain.Entities;

public class PropertyAssessmentAggregate
{
    public Guid Id { get; private set; }
    public Guid NeighbourhoodId { get; private set; }
    public int AssessmentYear { get; private set; }
    public int ResidentialPropertyCount { get; private set; }
    public decimal MedianAssessedValue { get; private set; }
    public decimal LowerQuartileAssessedValue { get; private set; }
    public decimal UpperQuartileAssessedValue { get; private set; }
    public int? MedianYearBuilt { get; private set; }
    public double? GaragePercentage { get; private set; }
    public double? SingleDetachedPercentage { get; private set; }
    public double? RowHousePercentage { get; private set; }
    public double? ApartmentPercentage { get; private set; }
    public int SourceRecordCount { get; private set; }
    public DateTime CalculatedUtc { get; private set; }

    private PropertyAssessmentAggregate() { }

    public static PropertyAssessmentAggregate Create(
        Guid neighbourhoodId,
        int assessmentYear,
        int propertyCount,
        decimal medianValue,
        decimal lowerQuartile,
        decimal upperQuartile,
        int? medianYearBuilt,
        double? garagePct,
        double? singleDetachedPct,
        double? rowHousePct,
        double? apartmentPct,
        int sourceRecordCount)
    {
        return new PropertyAssessmentAggregate
        {
            Id = Guid.CreateVersion7(),
            NeighbourhoodId = neighbourhoodId,
            AssessmentYear = assessmentYear,
            ResidentialPropertyCount = propertyCount,
            MedianAssessedValue = medianValue,
            LowerQuartileAssessedValue = lowerQuartile,
            UpperQuartileAssessedValue = upperQuartile,
            MedianYearBuilt = medianYearBuilt,
            GaragePercentage = garagePct,
            SingleDetachedPercentage = singleDetachedPct,
            RowHousePercentage = rowHousePct,
            ApartmentPercentage = apartmentPct,
            SourceRecordCount = sourceRecordCount,
            CalculatedUtc = DateTime.UtcNow
        };
    }
}
