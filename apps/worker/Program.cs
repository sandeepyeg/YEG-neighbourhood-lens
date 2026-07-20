using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Serilog;
using StackExchange.Redis;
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
    builder.Services.AddSingleton(_ =>
    {
        var dataSourceBuilder = new NpgsqlDataSourceBuilder(
            builder.Configuration.GetConnectionString("YegLens"));
        dataSourceBuilder.UseNetTopologySuite();
        return dataSourceBuilder.Build();
    });

    builder.Services.AddDbContext<YegLensDbContext>((sp, options) =>
        options.UseNpgsql(
            sp.GetRequiredService<NpgsqlDataSource>(),
            npgsql => npgsql.UseNetTopologySuite()));

    builder.Services.AddDbContextFactory<YegLensDbContext>((sp, options) =>
        options.UseNpgsql(
            sp.GetRequiredService<NpgsqlDataSource>(),
            npgsql => npgsql.UseNetTopologySuite()),
        lifetime: ServiceLifetime.Singleton);

    // Redis
    var redisConn = builder.Configuration.GetConnectionString("redis")
        ?? builder.Configuration.GetValue<string>("Redis:ConnectionString")
        ?? "localhost:6379";
    var redisConfig = ConfigurationOptions.Parse(redisConn);
    redisConfig.AbortOnConnectFail = false;
    redisConfig.ConnectTimeout = 5000;
    redisConfig.ClientName = "yeglens-worker";
    var redis = ConnectionMultiplexer.Connect(redisConfig);
    builder.Services.AddSingleton<IConnectionMultiplexer>(redis);
    builder.Services.AddSingleton<ICacheService, RedisCacheService>();
    builder.Services.AddSingleton<ICacheInvalidationPolicy, CacheInvalidationPolicy>();

    // RabbitMQ
    var rabbitHost = builder.Configuration.GetConnectionString("rabbitmq")
        ?? builder.Configuration.GetValue<string>("RabbitMQ:Host")
        ?? "localhost";
    var rabbitUser = builder.Configuration.GetValue<string>("RabbitMQ:Username") ?? "";
    var rabbitPass = builder.Configuration.GetValue<string>("RabbitMQ:Password") ?? "";
    builder.Services.AddSingleton<IMessageBus>(sp =>
    {
        var logger = sp.GetRequiredService<ILogger<RabbitMqMessageBus>>();
        var bus = new RabbitMqMessageBus(rabbitHost, rabbitUser, rabbitPass, logger);
        bus.DeclareTopologyAsync().GetAwaiter().GetResult();
        return bus;
    });

    // Socrata
    builder.Services.AddHttpClient<ISocrataClient, SocrataClient>();

    // Summary
    var enableAi = builder.Configuration.GetValue<bool>("FeatureFlags:EnableAiSummaries");
    var geminiApiKey = builder.Configuration.GetValue<string>("Gemini:ApiKey");
    if (enableAi && !string.IsNullOrWhiteSpace(geminiApiKey))
    {
        builder.Services.Configure<GeminiOptions>(builder.Configuration.GetSection("Gemini"));
        builder.Services.AddHttpClient<GeminiSummaryGenerator>(client =>
        {
            client.BaseAddress = new Uri("https://generativelanguage.googleapis.com/");
            client.DefaultRequestHeaders.Add("x-goog-api-key", geminiApiKey);
        });
        builder.Services.AddSingleton<INeighbourhoodSummaryGenerator, GeminiSummaryGenerator>();
    }
    else
    {
        builder.Services.AddSingleton<INeighbourhoodSummaryGenerator, DeterministicNeighbourhoodSummaryGenerator>();
    }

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
    builder.Services.AddSingleton<IImportOrchestrator, ImportOrchestrator>();
    builder.Services.AddHostedService<ImportWorker>();
    builder.Services.AddHostedService<ImportCommandConsumer>();
    builder.Services.AddHostedService<CacheInvalidationConsumer>();

    var host = builder.Build();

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
