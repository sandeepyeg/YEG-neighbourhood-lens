using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NetTopologySuite.IO;
using YegLens.Application.Interfaces;
using YegLens.Domain.Entities;
using YegLens.Infrastructure.Persistence;

namespace YegLens.Infrastructure.Importing;

public class NeighbourhoodImporter : BaseImporter
{
    private readonly YegLensDbContext _db;

    public NeighbourhoodImporter(
        ISocrataClient socrata,
        ILogger<NeighbourhoodImporter> logger,
        IMessageBus messageBus,
        YegLensDbContext db)
        : base(socrata, logger, messageBus)
    {
        _db = db;
    }

    public override string DatasetKey => "neighbourhoods";

    protected override bool RequiresUsableRecords => true;

    protected override async Task<(int, int, int, int)> ImportDataAsync(
        SocrataMetadata metadata, ImportBatch batch, CancellationToken cancellationToken)
    {
        ValidateColumns(metadata, "name", "neighbourhood_number", "geometry_multipolygon");

        var inserted = 0;
        var updated = 0;
        var rejected = 0;
        var fetched = 0;

        var geoJsonReader = new GeoJsonReader();

        var existingMap = await _db.Neighbourhoods
            .ToDictionaryAsync(n => n.CityNeighbourhoodId, n => n, cancellationToken);

        await foreach (var page in Socrata.GetRowsAsync(metadata.Id, 2000, cancellationToken))
        {
            var records = JsonSerializer.Deserialize<List<JsonElement>>(page) ?? new();
            fetched += records.Count;

            foreach (var record in records)
            {
                try
                {
                    var name = record.GetProperty("name").GetString()!;
                    var cityId = record.GetProperty("neighbourhood_number").GetString()!;
                    var slug = GenerateSlug(name);
                    var descriptiveName = TryGetString(record, "descriptive_name");
                    var description = TryGetString(record, "description");
                    var ward = TryGetString(record, "civic_ward_name");
                    var district = TryGetString(record, "district");

                    // Parse geometry
                    var geomJson = record.GetProperty("geometry_multipolygon").GetRawText();
                    var geometry = geoJsonReader.Read<NetTopologySuite.Geometries.MultiPolygon>(geomJson);

                    if (geometry == null || !geometry.IsValid)
                    {
                        rejected++;
                        Logger.LogWarning("Invalid geometry for neighbourhood {Name}", name);
                        continue;
                    }

                    var areaSqKm = geometry.Area * 111_319.9 * 111_319.9 *
                        Math.Cos(geometry.Centroid.Y * Math.PI / 180) / 1_000_000;
                    var centroid = geometry.Centroid;
                    var isResidential = true;

                    if (existingMap.TryGetValue(cityId, out var existing))
                    {
                        existing.UpdateFromImport(name, slug, descriptiveName, description,
                            ward, district, geometry, areaSqKm, centroid.Y, centroid.X, metadata.Id);
                        updated++;
                    }
                    else
                    {
                        var neighbourhood = Neighbourhood.Create(cityId, name, slug, descriptiveName, description,
                            null, isResidential, ward, district, geometry, areaSqKm, centroid.Y, centroid.X, metadata.Id);
                        _db.Neighbourhoods.Add(neighbourhood);
                        existingMap[cityId] = neighbourhood;
                        inserted++;
                    }
                }
                catch (Exception ex)
                {
                    rejected++;
                    Logger.LogWarning(ex, "Failed to parse neighbourhood record");
                }
            }

            await _db.SaveChangesAsync(cancellationToken);
        }

        return (fetched, inserted, updated, rejected);
    }

    private static string GenerateSlug(string name)
    {
        var slug = name.ToLowerInvariant();
        slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");
        slug = Regex.Replace(slug, @"\s+", "-");
        slug = Regex.Replace(slug, @"-+", "-");
        slug = slug.Trim('-');
        return slug;
    }

    private static string? TryGetString(JsonElement element, string property)
    {
        return element.TryGetProperty(property, out var value) && value.ValueKind != JsonValueKind.Null
            ? value.GetString()
            : null;
    }
}
