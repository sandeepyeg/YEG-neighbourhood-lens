using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

namespace YegLens.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:postgis", ",,");

            migrationBuilder.CreateTable(
                name: "Amenities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceRecordId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    AmenityType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    NeighbourhoodId = table.Column<Guid>(type: "uuid", nullable: true),
                    Location = table.Column<Point>(type: "geometry(Point, 4326)", nullable: true),
                    Address = table.Column<string>(type: "text", nullable: true),
                    IsAccessible = table.Column<bool>(type: "boolean", nullable: false),
                    IsSeasonal = table.Column<bool>(type: "boolean", nullable: false),
                    OperatingHoursJson = table.Column<string>(type: "text", nullable: true),
                    AttributesJson = table.Column<string>(type: "text", nullable: true),
                    SourceUpdatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ImportedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Amenities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BikeRouteSegments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceRecordId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    RouteType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Geometry = table.Column<MultiLineString>(type: "geometry(MultiLineString, 4326)", nullable: true),
                    LengthMetres = table.Column<double>(type: "double precision", nullable: false),
                    SourceUpdatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ImportedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AttributesJson = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BikeRouteSegments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CityTrees",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceRecordId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NeighbourhoodId = table.Column<Guid>(type: "uuid", nullable: true),
                    Location = table.Column<Point>(type: "geometry(Point, 4326)", nullable: true),
                    Species = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CommonName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Diameter = table.Column<double>(type: "double precision", nullable: true),
                    Condition = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    SourceUpdatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ImportedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CityTrees", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DataSources",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SocrataDatasetId = table.Column<string>(type: "text", nullable: false),
                    Category = table.Column<string>(type: "text", nullable: false),
                    SourceUrl = table.Column<string>(type: "text", nullable: false),
                    ExpectedGeometryType = table.Column<string>(type: "text", nullable: true),
                    ExpectedUpdateFrequency = table.Column<string>(type: "text", nullable: true),
                    Enabled = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    LastMetadataCheckUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastSuccessfulImportUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastAttemptUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastSourceModifiedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ImportedRecordCount = table.Column<int>(type: "integer", nullable: true),
                    FailureMessage = table.Column<string>(type: "text", nullable: true),
                    SchemaFingerprint = table.Column<string>(type: "text", nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DataSources", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DogBreedSnapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SnapshotDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    BreedName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    LicensedCount = table.Column<int>(type: "integer", nullable: false),
                    GeographicLevel = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    GeographicValue = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ImportedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DogBreedSnapshots", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FacilityNotices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceRecordId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    FacilityName = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    FacilityType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NoticeType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    StartUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    EndUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Location = table.Column<Point>(type: "geometry(Point, 4326)", nullable: true),
                    NeighbourhoodId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceUpdatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ImportedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FacilityNotices", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NaturalizedAreas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceRecordId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NeighbourhoodId = table.Column<Guid>(type: "uuid", nullable: true),
                    Geometry = table.Column<MultiPolygon>(type: "geometry(MultiPolygon, 4326)", nullable: true),
                    AreaSquareMetres = table.Column<double>(type: "double precision", nullable: false),
                    AttributesJson = table.Column<string>(type: "text", nullable: true),
                    SourceUpdatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ImportedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NaturalizedAreas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NeighbourhoodCurrentMetrics",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NeighbourhoodId = table.Column<Guid>(type: "uuid", nullable: false),
                    MetricsVersion = table.Column<int>(type: "integer", nullable: false),
                    ParksCount = table.Column<int>(type: "integer", nullable: false),
                    PlaygroundsCount = table.Column<int>(type: "integer", nullable: false),
                    AccessiblePlaygroundsCount = table.Column<int>(type: "integer", nullable: false),
                    LibrariesCount = table.Column<int>(type: "integer", nullable: false),
                    LibrariesNearbyCount = table.Column<int>(type: "integer", nullable: false),
                    SchoolsCount = table.Column<int>(type: "integer", nullable: false),
                    SchoolsNearbyCount = table.Column<int>(type: "integer", nullable: false),
                    TransitStopsCount = table.Column<int>(type: "integer", nullable: false),
                    TransitStopsPerSqKm = table.Column<double>(type: "double precision", nullable: false),
                    NearestLibraryKm = table.Column<double>(type: "double precision", nullable: true),
                    BuildingPermits12Months = table.Column<int>(type: "integer", nullable: false),
                    DevelopmentPermits12Months = table.Column<int>(type: "integer", nullable: false),
                    UnitsAdded12Months = table.Column<int>(type: "integer", nullable: false),
                    ActiveDisruptionCount = table.Column<int>(type: "integer", nullable: false),
                    RecreationFacilityCount = table.Column<int>(type: "integer", nullable: false),
                    NearestRecreationFacilityMetres = table.Column<double>(type: "double precision", nullable: true),
                    CommunityHallCount = table.Column<int>(type: "integer", nullable: false),
                    NearestCommunityHallMetres = table.Column<double>(type: "double precision", nullable: true),
                    SprayParkCount = table.Column<int>(type: "integer", nullable: false),
                    OutdoorPoolCount = table.Column<int>(type: "integer", nullable: false),
                    SportsFieldCount = table.Column<int>(type: "integer", nullable: false),
                    TennisCourtCount = table.Column<int>(type: "integer", nullable: false),
                    PublicWashroomCount = table.Column<int>(type: "integer", nullable: false),
                    AccessibleAmenityCount = table.Column<int>(type: "integer", nullable: false),
                    LrtStationCount = table.Column<int>(type: "integer", nullable: false),
                    NearestLrtStationMetres = table.Column<double>(type: "double precision", nullable: true),
                    TransitRoutesNearby = table.Column<int>(type: "integer", nullable: false),
                    BikeRouteLengthKm = table.Column<double>(type: "double precision", nullable: false),
                    NearestBikeRouteMetres = table.Column<double>(type: "double precision", nullable: true),
                    TreeCount = table.Column<int>(type: "integer", nullable: false),
                    TreesPerSquareKm = table.Column<double>(type: "double precision", nullable: false),
                    NaturalizedAreaPercentage = table.Column<double>(type: "double precision", nullable: false),
                    OffLeashAreaCount = table.Column<int>(type: "integer", nullable: false),
                    NearestOffLeashAreaMetres = table.Column<double>(type: "double precision", nullable: true),
                    LicensedDogCount = table.Column<int>(type: "integer", nullable: false),
                    LicensedCatCount = table.Column<int>(type: "integer", nullable: false),
                    LicensedDogsPerThousandProperties = table.Column<double>(type: "double precision", nullable: false),
                    LicensedCatsPerThousandProperties = table.Column<double>(type: "double precision", nullable: false),
                    ActiveFacilityNoticeCount = table.Column<int>(type: "integer", nullable: false),
                    ActiveTrailClosureCount = table.Column<int>(type: "integer", nullable: false),
                    ActiveSnowRouteCount = table.Column<int>(type: "integer", nullable: false),
                    CalculatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NeighbourhoodCurrentMetrics", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NeighbourhoodPercentiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NeighbourhoodId = table.Column<Guid>(type: "uuid", nullable: false),
                    MetricsVersion = table.Column<int>(type: "integer", nullable: false),
                    ParksPercentile = table.Column<double>(type: "double precision", nullable: false),
                    PlaygroundsPercentile = table.Column<double>(type: "double precision", nullable: false),
                    AccessiblePlaygroundsPercentile = table.Column<double>(type: "double precision", nullable: false),
                    TransitStopsPerSqKmPercentile = table.Column<double>(type: "double precision", nullable: false),
                    MedianAssessedValuePercentile = table.Column<double>(type: "double precision", nullable: false),
                    MedianYearBuiltPercentile = table.Column<double>(type: "double precision", nullable: false),
                    BuildingPermits12MonthsPercentile = table.Column<double>(type: "double precision", nullable: false),
                    ActiveDisruptionsPercentile = table.Column<double>(type: "double precision", nullable: false),
                    RecreationFacilityPercentile = table.Column<double>(type: "double precision", nullable: false),
                    SprayParkPercentile = table.Column<double>(type: "double precision", nullable: false),
                    SportsFieldPercentile = table.Column<double>(type: "double precision", nullable: false),
                    TransitStopsPlusLrtPercentile = table.Column<double>(type: "double precision", nullable: false),
                    BikeRoutePercentile = table.Column<double>(type: "double precision", nullable: false),
                    TreeDensityPercentile = table.Column<double>(type: "double precision", nullable: false),
                    NaturalizedAreaPercentile = table.Column<double>(type: "double precision", nullable: false),
                    OffLeashPercentile = table.Column<double>(type: "double precision", nullable: false),
                    AccessibleAmenityPercentile = table.Column<double>(type: "double precision", nullable: false),
                    CalculatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NeighbourhoodPercentiles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NeighbourhoodPetSnapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NeighbourhoodId = table.Column<Guid>(type: "uuid", nullable: false),
                    SnapshotDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PetType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    LicensedCount = table.Column<int>(type: "integer", nullable: false),
                    ResidentialPropertyCount = table.Column<int>(type: "integer", nullable: false),
                    LicensedPetsPerThousandProperties = table.Column<double>(type: "double precision", nullable: false),
                    SourceRecordCount = table.Column<int>(type: "integer", nullable: false),
                    ImportedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NeighbourhoodPetSnapshots", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Neighbourhoods",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CityNeighbourhoodId = table.Column<string>(type: "text", nullable: false),
                    Slug = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    DescriptiveName = table.Column<string>(type: "text", nullable: true),
                    Description = table.Column<string>(type: "text", nullable: true),
                    NeighbourhoodType = table.Column<string>(type: "text", nullable: true),
                    IsResidential = table.Column<bool>(type: "boolean", nullable: false),
                    Ward = table.Column<string>(type: "text", nullable: true),
                    District = table.Column<string>(type: "text", nullable: true),
                    Geometry = table.Column<MultiPolygon>(type: "geometry(MultiPolygon, 4326)", nullable: true),
                    GeometrySourceId = table.Column<string>(type: "text", nullable: true),
                    GeometryEffectiveDate = table.Column<DateOnly>(type: "date", nullable: true),
                    AreaSqKm = table.Column<double>(type: "double precision", nullable: false),
                    CentroidLat = table.Column<double>(type: "double precision", nullable: false),
                    CentroidLng = table.Column<double>(type: "double precision", nullable: false),
                    GeometryVersion = table.Column<int>(type: "integer", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Neighbourhoods", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NeighbourhoodSummaries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NeighbourhoodId = table.Column<Guid>(type: "uuid", nullable: false),
                    MetricsVersion = table.Column<int>(type: "integer", nullable: false),
                    PromptVersion = table.Column<string>(type: "text", nullable: true),
                    ModelName = table.Column<string>(type: "text", nullable: true),
                    Overview = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Strengths = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: false),
                    Tradeoffs = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: false),
                    RecentChanges = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: false),
                    VerificationItems = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: false),
                    DataLimitations = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    IsAiGenerated = table.Column<bool>(type: "boolean", nullable: false),
                    GeneratedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NeighbourhoodSummaries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OutboxMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    EventData = table.Column<string>(type: "text", nullable: false),
                    OccurredUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ProcessedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Error = table.Column<string>(type: "text", nullable: true),
                    RetryCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutboxMessages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PropertyAssessmentAggregates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NeighbourhoodId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentYear = table.Column<int>(type: "integer", nullable: false),
                    ResidentialPropertyCount = table.Column<int>(type: "integer", nullable: false),
                    MedianAssessedValue = table.Column<decimal>(type: "numeric", nullable: false),
                    LowerQuartileAssessedValue = table.Column<decimal>(type: "numeric", nullable: false),
                    UpperQuartileAssessedValue = table.Column<decimal>(type: "numeric", nullable: false),
                    MedianYearBuilt = table.Column<int>(type: "integer", nullable: true),
                    GaragePercentage = table.Column<double>(type: "double precision", nullable: true),
                    SingleDetachedPercentage = table.Column<double>(type: "double precision", nullable: true),
                    RowHousePercentage = table.Column<double>(type: "double precision", nullable: true),
                    ApartmentPercentage = table.Column<double>(type: "double precision", nullable: true),
                    SourceRecordCount = table.Column<int>(type: "integer", nullable: false),
                    CalculatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PropertyAssessmentAggregates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ServiceRequestAggregates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NeighbourhoodId = table.Column<Guid>(type: "uuid", nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Month = table.Column<int>(type: "integer", nullable: false),
                    ServiceCategory = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    RequestCount = table.Column<int>(type: "integer", nullable: false),
                    ResidentialPropertyCount = table.Column<int>(type: "integer", nullable: false),
                    RequestsPerThousandProperties = table.Column<double>(type: "double precision", nullable: false),
                    CalculatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceRequestAggregates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SnowClearingRoutes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceRecordId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RouteType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Geometry = table.Column<Geometry>(type: "geometry", nullable: true),
                    StatusUpdatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ImportedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SnowClearingRoutes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TrailAndParkNotices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceRecordId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NoticeType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    StartUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    EndUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Geometry = table.Column<Geometry>(type: "geometry", nullable: true),
                    NeighbourhoodId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    SourceUpdatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ImportedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrailAndParkNotices", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ImportBatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DataSourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    FetchedCount = table.Column<int>(type: "integer", nullable: false),
                    InsertedCount = table.Column<int>(type: "integer", nullable: false),
                    UpdatedCount = table.Column<int>(type: "integer", nullable: false),
                    RejectedCount = table.Column<int>(type: "integer", nullable: false),
                    Checkpoint = table.Column<string>(type: "text", nullable: true),
                    SchemaFingerprint = table.Column<string>(type: "text", nullable: true),
                    ErrorMessage = table.Column<string>(type: "text", nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportBatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ImportBatches_DataSources_DataSourceId",
                        column: x => x.DataSourceId,
                        principalTable: "DataSources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Amenities_Location",
                table: "Amenities",
                column: "Location")
                .Annotation("Npgsql:IndexMethod", "GIST");

            migrationBuilder.CreateIndex(
                name: "IX_Amenities_NeighbourhoodId",
                table: "Amenities",
                column: "NeighbourhoodId");

            migrationBuilder.CreateIndex(
                name: "IX_Amenities_SourceKey_AmenityType",
                table: "Amenities",
                columns: new[] { "SourceKey", "AmenityType" });

            migrationBuilder.CreateIndex(
                name: "IX_Amenities_SourceRecordId",
                table: "Amenities",
                column: "SourceRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_BikeRouteSegments_Geometry",
                table: "BikeRouteSegments",
                column: "Geometry")
                .Annotation("Npgsql:IndexMethod", "GIST");

            migrationBuilder.CreateIndex(
                name: "IX_BikeRouteSegments_SourceRecordId",
                table: "BikeRouteSegments",
                column: "SourceRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_CityTrees_Location",
                table: "CityTrees",
                column: "Location")
                .Annotation("Npgsql:IndexMethod", "GIST");

            migrationBuilder.CreateIndex(
                name: "IX_CityTrees_NeighbourhoodId",
                table: "CityTrees",
                column: "NeighbourhoodId");

            migrationBuilder.CreateIndex(
                name: "IX_CityTrees_SourceRecordId",
                table: "CityTrees",
                column: "SourceRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_DataSources_Key",
                table: "DataSources",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DataSources_SocrataDatasetId",
                table: "DataSources",
                column: "SocrataDatasetId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DogBreedSnapshots_SnapshotDate_BreedName",
                table: "DogBreedSnapshots",
                columns: new[] { "SnapshotDate", "BreedName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FacilityNotices_IsActive_NeighbourhoodId",
                table: "FacilityNotices",
                columns: new[] { "IsActive", "NeighbourhoodId" });

            migrationBuilder.CreateIndex(
                name: "IX_FacilityNotices_SourceRecordId",
                table: "FacilityNotices",
                column: "SourceRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportBatches_DataSourceId",
                table: "ImportBatches",
                column: "DataSourceId");

            migrationBuilder.CreateIndex(
                name: "IX_NaturalizedAreas_Geometry",
                table: "NaturalizedAreas",
                column: "Geometry")
                .Annotation("Npgsql:IndexMethod", "GIST");

            migrationBuilder.CreateIndex(
                name: "IX_NaturalizedAreas_NeighbourhoodId",
                table: "NaturalizedAreas",
                column: "NeighbourhoodId");

            migrationBuilder.CreateIndex(
                name: "IX_NaturalizedAreas_SourceRecordId",
                table: "NaturalizedAreas",
                column: "SourceRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_NeighbourhoodCurrentMetrics_NeighbourhoodId",
                table: "NeighbourhoodCurrentMetrics",
                column: "NeighbourhoodId");

            migrationBuilder.CreateIndex(
                name: "IX_NeighbourhoodPercentiles_NeighbourhoodId",
                table: "NeighbourhoodPercentiles",
                column: "NeighbourhoodId");

            migrationBuilder.CreateIndex(
                name: "IX_NeighbourhoodPetSnapshots_NeighbourhoodId_SnapshotDate_PetT~",
                table: "NeighbourhoodPetSnapshots",
                columns: new[] { "NeighbourhoodId", "SnapshotDate", "PetType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Neighbourhoods_CityNeighbourhoodId",
                table: "Neighbourhoods",
                column: "CityNeighbourhoodId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Neighbourhoods_Geometry",
                table: "Neighbourhoods",
                column: "Geometry")
                .Annotation("Npgsql:IndexMethod", "GIST");

            migrationBuilder.CreateIndex(
                name: "IX_Neighbourhoods_IsResidential",
                table: "Neighbourhoods",
                column: "IsResidential");

            migrationBuilder.CreateIndex(
                name: "IX_Neighbourhoods_Slug",
                table: "Neighbourhoods",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NeighbourhoodSummaries_NeighbourhoodId_MetricsVersion",
                table: "NeighbourhoodSummaries",
                columns: new[] { "NeighbourhoodId", "MetricsVersion" });

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_ProcessedUtc_OccurredUtc",
                table: "OutboxMessages",
                columns: new[] { "ProcessedUtc", "OccurredUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PropertyAssessmentAggregates_NeighbourhoodId_AssessmentYear",
                table: "PropertyAssessmentAggregates",
                columns: new[] { "NeighbourhoodId", "AssessmentYear" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ServiceRequestAggregates_NeighbourhoodId_Year_Month_Service~",
                table: "ServiceRequestAggregates",
                columns: new[] { "NeighbourhoodId", "Year", "Month", "ServiceCategory" });

            migrationBuilder.CreateIndex(
                name: "IX_SnowClearingRoutes_Geometry",
                table: "SnowClearingRoutes",
                column: "Geometry")
                .Annotation("Npgsql:IndexMethod", "GIST");

            migrationBuilder.CreateIndex(
                name: "IX_SnowClearingRoutes_SourceRecordId",
                table: "SnowClearingRoutes",
                column: "SourceRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_TrailAndParkNotices_Geometry",
                table: "TrailAndParkNotices",
                column: "Geometry")
                .Annotation("Npgsql:IndexMethod", "GIST");

            migrationBuilder.CreateIndex(
                name: "IX_TrailAndParkNotices_IsActive_NeighbourhoodId",
                table: "TrailAndParkNotices",
                columns: new[] { "IsActive", "NeighbourhoodId" });

            migrationBuilder.CreateIndex(
                name: "IX_TrailAndParkNotices_SourceRecordId",
                table: "TrailAndParkNotices",
                column: "SourceRecordId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Amenities");

            migrationBuilder.DropTable(
                name: "BikeRouteSegments");

            migrationBuilder.DropTable(
                name: "CityTrees");

            migrationBuilder.DropTable(
                name: "DogBreedSnapshots");

            migrationBuilder.DropTable(
                name: "FacilityNotices");

            migrationBuilder.DropTable(
                name: "ImportBatches");

            migrationBuilder.DropTable(
                name: "NaturalizedAreas");

            migrationBuilder.DropTable(
                name: "NeighbourhoodCurrentMetrics");

            migrationBuilder.DropTable(
                name: "NeighbourhoodPercentiles");

            migrationBuilder.DropTable(
                name: "NeighbourhoodPetSnapshots");

            migrationBuilder.DropTable(
                name: "Neighbourhoods");

            migrationBuilder.DropTable(
                name: "NeighbourhoodSummaries");

            migrationBuilder.DropTable(
                name: "OutboxMessages");

            migrationBuilder.DropTable(
                name: "PropertyAssessmentAggregates");

            migrationBuilder.DropTable(
                name: "ServiceRequestAggregates");

            migrationBuilder.DropTable(
                name: "SnowClearingRoutes");

            migrationBuilder.DropTable(
                name: "TrailAndParkNotices");

            migrationBuilder.DropTable(
                name: "DataSources");
        }
    }
}
