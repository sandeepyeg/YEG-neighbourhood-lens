using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class PropertyAssessmentImporter : BaseImporter
{
    private readonly YegLensDbContext _db;

    public PropertyAssessmentImporter(
        ISocrataClient socrata,
        ILogger<PropertyAssessmentImporter> logger,
        IMessageBus messageBus,
        YegLensDbContext db)
        : base(socrata, logger, messageBus)
    {
        _db = db;
    }

    public override string DatasetKey => "current_assessments";

    protected override bool RequiresUsableRecords => true;

    protected override bool ValidateColumns(SocrataMetadata metadata, params string[] required)
    {
        // Current assessment dataset IDs
        var keyColumns = metadata.Columns.Select(c => c.Name).ToHashSet();
        if (!keyColumns.Contains("neighbourhood_id"))
            throw new InvalidOperationException("Missing neighbourhood_id column");
        if (!keyColumns.Contains("assessed_value"))
            throw new InvalidOperationException("Missing assessed_value column");
        return true;
    }

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        var neighbourhoods = await _db.Neighbourhoods
            .Where(n => n.IsResidential)
            .ToDictionaryAsync(n => n.CityNeighbourhoodId, n => n, cancellationToken);

        var recordsByNbh = new Dictionary<string, List<decimal>>();
        var garageByNbh = new Dictionary<string, int>();
        var housingRowsByNbh = new Dictionary<string, List<HousingAccountRow>>();
        var fetched = 0;
        var rejected = 0;

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 5000, cancellationToken))
        {

            var records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();
            fetched += records.Count;

            foreach (var record in records)
            {
                try
                {
                    var nbhId = record.GetProperty("neighbourhood_id").GetString()!;
                    if (!neighbourhoods.ContainsKey(nbhId)) continue;
                    if (!IsResidentialAssessment(record)) continue;

                    var valueStr = record.GetProperty("assessed_value").GetString();
                    if (string.IsNullOrWhiteSpace(valueStr)) { rejected++; continue; }

                    var value = decimal.Parse(valueStr.Replace(",", "").Replace("$", ""));
                    if (value <= 0) { rejected++; continue; }

                    if (!recordsByNbh.ContainsKey(nbhId))
                        recordsByNbh[nbhId] = new();
                    recordsByNbh[nbhId].Add(value);

                    if (!housingRowsByNbh.ContainsKey(nbhId))
                        housingRowsByNbh[nbhId] = new();
                    housingRowsByNbh[nbhId].Add(new HousingAccountRow(
                        AddressKey(record),
                        !string.IsNullOrWhiteSpace(GetString(record, "suite"))));

                    // Garage
                    if (record.TryGetProperty("garage", out var garage) && garage.ValueKind != JsonValueKind.Null)
                    {
                        if (!garageByNbh.ContainsKey(nbhId)) garageByNbh[nbhId] = 0;
                        if (garage.GetString() == "Y") garageByNbh[nbhId]++;
                    }
                }
                catch { rejected++; }
            }
        }

        if (recordsByNbh.Count == 0)
            throw new InvalidOperationException("Current assessment import returned no usable rows; keeping existing aggregates");

        // Aggregate and persist
        var currentYear = DateTime.UtcNow.Year;
        var existing = await _db.PropertyAssessmentAggregates
            .Where(a => a.AssessmentYear == currentYear)
            .ToListAsync(cancellationToken);
        _db.PropertyAssessmentAggregates.RemoveRange(existing);
        await _db.SaveChangesAsync(cancellationToken);

        var inserted = 0;
        foreach (var (nbhId, values) in recordsByNbh)
        {
            if (values.Count == 0) continue;

            var sorted = values.OrderBy(v => v).ToList();
            var median = sorted.Count % 2 == 0
                ? (sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) / 2
                : sorted[sorted.Count / 2];
            var lowerQuartile = sorted[sorted.Count / 4];
            var upperQuartile = sorted[sorted.Count * 3 / 4];
            var garageCount = garageByNbh.GetValueOrDefault(nbhId, 0);
            var garagePct = values.Count > 0 ? (double)garageCount / values.Count * 100 : 0;
            var housingMix = CalculateHousingMix(housingRowsByNbh.GetValueOrDefault(nbhId, new()));

            var nbh = neighbourhoods[nbhId];
            var aggregate = PropertyAssessmentAggregate.Create(
                nbh.Id, currentYear, values.Count, median,
                lowerQuartile, upperQuartile, null, garagePct,
                housingMix.SingleDetachedPct, housingMix.RowHousePct, housingMix.ApartmentPct, fetched);

            _db.PropertyAssessmentAggregates.Add(aggregate);
            inserted++;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (fetched, inserted, 0, rejected);
    }

    private static bool IsResidentialAssessment(JsonElement record)
    {
        var taxClass = GetString(record, "tax_class");
        return taxClass is "Residential" or "Other Residential";
    }

    private static HousingMix CalculateHousingMix(List<HousingAccountRow> rows)
    {
        if (rows.Count == 0)
            return new HousingMix(null, null, null);

        var addressCounts = rows
            .Where(row => !string.IsNullOrWhiteSpace(row.AddressKey))
            .GroupBy(row => row.AddressKey)
            .ToDictionary(g => g.Key, g => g.Count());

        var singleDetached = 0;
        var rowHouse = 0;
        var apartment = 0;

        foreach (var row in rows)
        {
            var accountCountAtAddress = !string.IsNullOrWhiteSpace(row.AddressKey)
                ? addressCounts.GetValueOrDefault(row.AddressKey)
                : 1;

            if (row.HasSuite || accountCountAtAddress >= 5)
                apartment++;
            else if (accountCountAtAddress >= 2)
                rowHouse++;
            else
                singleDetached++;
        }

        var total = rows.Count;
        return new HousingMix(
            singleDetached / (double)total * 100,
            rowHouse / (double)total * 100,
            apartment / (double)total * 100);
    }

    private static string AddressKey(JsonElement record)
    {
        var houseNumber = GetString(record, "house_number");
        var streetName = GetString(record, "street_name");
        var address = string.Join(" ", new[] { houseNumber, streetName }
            .Where(value => !string.IsNullOrWhiteSpace(value)))
            .Trim()
            .ToUpperInvariant();

        if (!string.IsNullOrWhiteSpace(address))
            return address;

        return (GetString(record, "point_location") ?? "").Trim().ToUpperInvariant();
    }

    private static string? GetString(JsonElement record, string propertyName) =>
        record.TryGetProperty(propertyName, out var value) && value.ValueKind != JsonValueKind.Null
            ? value.GetString()
            : null;

    private sealed record HousingAccountRow(string AddressKey, bool HasSuite);

    private sealed record HousingMix(double? SingleDetachedPct, double? RowHousePct, double? ApartmentPct);
}
