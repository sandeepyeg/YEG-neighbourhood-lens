using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using YegLens.Application.Interfaces;
using YegLens.Infrastructure.Caching;
using YegLens.Infrastructure.Data;
using YegLens.Infrastructure.Importing;
using YegLens.Infrastructure.Messaging;
using YegLens.Infrastructure.Persistence;
using YegLens.Infrastructure.Socrata;
using YegLens.Worker;

Log.Logger = new LoggerConfiguration()
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = Host.CreateApplicationBuilder(args);

    builder.Services.AddSerilog((_, config) =>
        config.Enrich.FromLogContext()
              .WriteTo.Console());

    // Database
    builder.Services.AddDbContext<YegLensDbContext>(options =>
        options.UseNpgsql(
            builder.Configuration.GetConnectionString("YegLens"),
            npgsql => npgsql.UseNetTopologySuite()));

    // Redis
    var redisConn = builder.Configuration.GetConnectionString("redis")
        ?? builder.Configuration.GetValue<string>("Redis:ConnectionString")
        ?? "localhost:6379";
    builder.Services.AddSingleton<ICacheService>(_ => new RedisCacheService(redisConn));

    // RabbitMQ
    var rabbitHost = builder.Configuration.GetConnectionString("rabbitmq")
        ?? builder.Configuration.GetValue<string>("RabbitMQ:Host")
        ?? "localhost";
    var rabbitUser = builder.Configuration.GetValue<string>("RabbitMQ:Username") ?? "yeglens";
    var rabbitPass = builder.Configuration.GetValue<string>("RabbitMQ:Password") ?? "yeglens_dev";
    builder.Services.AddSingleton<IMessageBus>(_ => new RabbitMqMessageBus(rabbitHost, rabbitUser, rabbitPass));

    // Socrata
    builder.Services.AddHttpClient<ISocrataClient, SocrataClient>();

    // Summary
    builder.Services.AddSingleton<INeighbourhoodSummaryGenerator, DeterministicNeighbourhoodSummaryGenerator>();

    // Importers
    builder.Services.AddTransient<NeighbourhoodImporter>();
    builder.Services.AddTransient<PropertyAssessmentImporter>();
    builder.Services.AddTransient<BuildingPermitImporter>();
    builder.Services.AddTransient<TrafficDisruptionImporter>();
    builder.Services.AddTransient<ServiceRequestImporter>();
    builder.Services.AddTransient<ParkImporter>();
    builder.Services.AddTransient<PlaygroundImporter>();
    builder.Services.AddTransient<LibraryImporter>();
    builder.Services.AddTransient<TransitStopImporter>();
    builder.Services.AddTransient<SchoolImporter>();
    builder.Services.AddTransient<DevelopmentPermitImporter>();
    builder.Services.AddTransient<HistoricalAssessmentImporter>();
    builder.Services.AddTransient<RecreationFacilityImporter>();
    builder.Services.AddTransient<CommunityLeagueHallImporter>();
    builder.Services.AddTransient<SprayParkImporter>();
    builder.Services.AddTransient<OutdoorPoolImporter>();
    builder.Services.AddTransient<SportsFieldImporter>();
    builder.Services.AddTransient<TennisCourtImporter>();
    builder.Services.AddTransient<GreenShackImporter>();
    builder.Services.AddTransient<FacilityNotificationImporter>();
    builder.Services.AddTransient<LrtStationImporter>();
    builder.Services.AddTransient<BikeRouteImporter>();
    builder.Services.AddTransient<TrailAndParkClosureImporter>();
    builder.Services.AddTransient<CityTreeImporter>();
    builder.Services.AddTransient<NaturalizedAreaImporter>();
    builder.Services.AddTransient<PublicWashroomImporter>();
    builder.Services.AddTransient<PetLicenseImporter>();
    builder.Services.AddTransient<DogBreedImporter>();
    builder.Services.AddTransient<OffLeashAreaImporter>();
    builder.Services.AddTransient<SnowClearingImporter>();
    builder.Services.AddTransient<AggregationService>();

    // Worker
    builder.Services.AddHostedService<ImportWorker>();

    var host = builder.Build();

    // Ensure database + dataset registry
    using (var scope = host.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<YegLensDbContext>();
        await db.Database.EnsureCreatedAsync();
        Npgsql.NpgsqlConnection.ClearAllPools();
        if (!db.DataSources.Any())
        {
            db.DataSources.AddRange(DatasetRegistry.Entries);
            await db.SaveChangesAsync();
        }
    }

    await host.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Worker terminated unexpectedly");
}
finally
{
    await Log.CloseAndFlushAsync();
}
