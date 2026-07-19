using Microsoft.EntityFrameworkCore;
using YegLens.Domain.Entities;

namespace YegLens.Infrastructure.Persistence;

public class YegLensDbContext : DbContext
{
    public YegLensDbContext(DbContextOptions<YegLensDbContext> options) : base(options) { }

    public DbSet<Neighbourhood> Neighbourhoods => Set<Neighbourhood>();
    public DbSet<DataSource> DataSources => Set<DataSource>();
    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();
    public DbSet<PropertyAssessmentAggregate> PropertyAssessmentAggregates => Set<PropertyAssessmentAggregate>();
    public DbSet<ServiceRequestAggregate> ServiceRequestAggregates => Set<ServiceRequestAggregate>();
    public DbSet<NeighbourhoodCurrentMetric> NeighbourhoodCurrentMetrics => Set<NeighbourhoodCurrentMetric>();
    public DbSet<NeighbourhoodPercentile> NeighbourhoodPercentiles => Set<NeighbourhoodPercentile>();
    public DbSet<NeighbourhoodSummary> NeighbourhoodSummaries => Set<NeighbourhoodSummary>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<Amenity> Amenities => Set<Amenity>();
    public DbSet<BikeRouteSegment> BikeRouteSegments => Set<BikeRouteSegment>();
    public DbSet<CityTree> CityTrees => Set<CityTree>();
    public DbSet<NaturalizedArea> NaturalizedAreas => Set<NaturalizedArea>();
    public DbSet<FacilityNotice> FacilityNotices => Set<FacilityNotice>();
    public DbSet<SnowClearingRoute> SnowClearingRoutes => Set<SnowClearingRoute>();
    public DbSet<TrailAndParkNotice> TrailAndParkNotices => Set<TrailAndParkNotice>();
    public DbSet<NeighbourhoodPetSnapshot> NeighbourhoodPetSnapshots => Set<NeighbourhoodPetSnapshot>();
    public DbSet<DogBreedSnapshot> DogBreedSnapshots => Set<DogBreedSnapshot>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("postgis");

        modelBuilder.Entity<Neighbourhood>(e =>
        {
            e.HasKey(n => n.Id);
            e.HasIndex(n => n.CityNeighbourhoodId).IsUnique();
            e.HasIndex(n => n.Slug).IsUnique();
            e.HasIndex(n => n.IsResidential);
            e.Property(n => n.Geometry).HasColumnType("geometry(MultiPolygon, 4326)");
            e.Property(n => n.Slug).HasMaxLength(200);
            e.Property(n => n.Name).HasMaxLength(200);
            e.HasIndex(n => n.Geometry).HasMethod("GIST");
        });

        modelBuilder.Entity<DataSource>(e =>
        {
            e.HasKey(d => d.Id);
            e.HasIndex(d => d.Key).IsUnique();
            e.HasIndex(d => d.SocrataDatasetId).IsUnique();
            e.Property(d => d.Key).HasMaxLength(100);
            e.Property(d => d.DisplayName).HasMaxLength(200);
        });

        modelBuilder.Entity<ImportBatch>(e =>
        {
            e.HasKey(i => i.Id);
            e.HasIndex(i => i.DataSourceId);
            e.HasOne<DataSource>().WithMany().HasForeignKey(i => i.DataSourceId);
        });

        modelBuilder.Entity<PropertyAssessmentAggregate>(e =>
        {
            e.HasKey(p => p.Id);
            e.HasIndex(p => new { p.NeighbourhoodId, p.AssessmentYear }).IsUnique();
        });

        modelBuilder.Entity<ServiceRequestAggregate>(e =>
        {
            e.HasKey(s => s.Id);
            e.HasIndex(s => new { s.NeighbourhoodId, s.Year, s.Month, s.ServiceCategory });
            e.Property(s => s.ServiceCategory).HasMaxLength(200);
        });

        modelBuilder.Entity<NeighbourhoodCurrentMetric>(e =>
        {
            e.HasKey(m => m.Id);
            e.HasIndex(m => m.NeighbourhoodId);
        });

        modelBuilder.Entity<NeighbourhoodPercentile>(e =>
        {
            e.HasKey(p => p.Id);
            e.HasIndex(p => p.NeighbourhoodId);
        });

        modelBuilder.Entity<NeighbourhoodSummary>(e =>
        {
            e.HasKey(s => s.Id);
            e.HasIndex(s => new { s.NeighbourhoodId, s.MetricsVersion });
            e.Property(s => s.Overview).HasMaxLength(2000);
            e.Property(s => s.Strengths).HasMaxLength(5000);
            e.Property(s => s.Tradeoffs).HasMaxLength(5000);
            e.Property(s => s.RecentChanges).HasMaxLength(5000);
            e.Property(s => s.VerificationItems).HasMaxLength(5000);
            e.Property(s => s.DataLimitations).HasMaxLength(2000);
        });

        modelBuilder.Entity<OutboxMessage>(e =>
        {
            e.HasKey(o => o.Id);
            e.HasIndex(o => new { o.ProcessedUtc, o.OccurredUtc });
            e.Property(o => o.EventType).HasMaxLength(200);
        });

        modelBuilder.Entity<Amenity>(e =>
        {
            e.HasKey(a => a.Id);
            e.HasIndex(a => a.SourceRecordId);
            e.HasIndex(a => new { a.SourceKey, a.AmenityType });
            e.HasIndex(a => a.NeighbourhoodId);
            e.Property(a => a.SourceRecordId).HasMaxLength(200);
            e.Property(a => a.SourceKey).HasMaxLength(100);
            e.Property(a => a.AmenityType).HasMaxLength(50);
            e.Property(a => a.Name).HasMaxLength(300);
            e.Property(a => a.Location).HasColumnType("geometry(Point, 4326)");
            e.HasIndex(a => a.Location).HasMethod("GIST");
        });

        modelBuilder.Entity<BikeRouteSegment>(e =>
        {
            e.HasKey(b => b.Id);
            e.HasIndex(b => b.SourceRecordId);
            e.Property(b => b.SourceRecordId).HasMaxLength(200);
            e.Property(b => b.RouteType).HasMaxLength(50);
            e.Property(b => b.Status).HasMaxLength(50);
            e.Property(b => b.Geometry).HasColumnType("geometry(MultiLineString, 4326)");
            e.HasIndex(b => b.Geometry).HasMethod("GIST");
        });

        modelBuilder.Entity<CityTree>(e =>
        {
            e.HasKey(t => t.Id);
            e.HasIndex(t => t.SourceRecordId);
            e.HasIndex(t => t.NeighbourhoodId);
            e.Property(t => t.SourceRecordId).HasMaxLength(200);
            e.Property(t => t.Species).HasMaxLength(200);
            e.Property(t => t.CommonName).HasMaxLength(200);
            e.Property(t => t.Condition).HasMaxLength(50);
            e.Property(t => t.Location).HasColumnType("geometry(Point, 4326)");
            e.HasIndex(t => t.Location).HasMethod("GIST");
        });

        modelBuilder.Entity<NaturalizedArea>(e =>
        {
            e.HasKey(n => n.Id);
            e.HasIndex(n => n.SourceRecordId);
            e.HasIndex(n => n.NeighbourhoodId);
            e.Property(n => n.SourceRecordId).HasMaxLength(200);
            e.Property(n => n.Geometry).HasColumnType("geometry(MultiPolygon, 4326)");
            e.HasIndex(n => n.Geometry).HasMethod("GIST");
        });

        modelBuilder.Entity<FacilityNotice>(e =>
        {
            e.HasKey(f => f.Id);
            e.HasIndex(f => f.SourceRecordId);
            e.HasIndex(f => new { f.IsActive, f.NeighbourhoodId });
            e.Property(f => f.SourceRecordId).HasMaxLength(200);
            e.Property(f => f.FacilityName).HasMaxLength(300);
            e.Property(f => f.FacilityType).HasMaxLength(100);
            e.Property(f => f.NoticeType).HasMaxLength(100);
            e.Property(f => f.Title).HasMaxLength(500);
            e.Property(f => f.Location).HasColumnType("geometry(Point, 4326)");
        });

        modelBuilder.Entity<SnowClearingRoute>(e =>
        {
            e.HasKey(s => s.Id);
            e.HasIndex(s => s.SourceRecordId);
            e.Property(s => s.SourceRecordId).HasMaxLength(200);
            e.Property(s => s.Status).HasMaxLength(50);
            e.Property(s => s.RouteType).HasMaxLength(50);
            e.Property(s => s.Geometry).HasColumnType("geometry");
            e.HasIndex(s => s.Geometry).HasMethod("GIST");
        });

        modelBuilder.Entity<TrailAndParkNotice>(e =>
        {
            e.HasKey(t => t.Id);
            e.HasIndex(t => t.SourceRecordId);
            e.HasIndex(t => new { t.IsActive, t.NeighbourhoodId });
            e.Property(t => t.SourceRecordId).HasMaxLength(200);
            e.Property(t => t.NoticeType).HasMaxLength(100);
            e.Property(t => t.Title).HasMaxLength(500);
            e.Property(t => t.Geometry).HasColumnType("geometry");
            e.HasIndex(t => t.Geometry).HasMethod("GIST");
        });

        modelBuilder.Entity<NeighbourhoodPetSnapshot>(e =>
        {
            e.HasKey(p => p.Id);
            e.HasIndex(p => new { p.NeighbourhoodId, p.SnapshotDate, p.PetType }).IsUnique();
            e.Property(p => p.PetType).HasMaxLength(50);
        });

        modelBuilder.Entity<DogBreedSnapshot>(e =>
        {
            e.HasKey(d => d.Id);
            e.HasIndex(d => new { d.SnapshotDate, d.BreedName }).IsUnique();
            e.Property(d => d.BreedName).HasMaxLength(200);
            e.Property(d => d.GeographicLevel).HasMaxLength(50);
            e.Property(d => d.GeographicValue).HasMaxLength(100);
        });
    }
}
