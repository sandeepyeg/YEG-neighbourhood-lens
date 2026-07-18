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
    }
}
