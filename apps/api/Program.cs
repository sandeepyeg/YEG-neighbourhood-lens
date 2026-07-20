using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Serilog;
using StackExchange.Redis;
using YegLens.Api;
using YegLens.Api.HealthChecks;
using YegLens.Api.Middleware;
using YegLens.Application.Interfaces;
using YegLens.Infrastructure.Caching;
using YegLens.Infrastructure.Data;
using YegLens.Infrastructure.Messaging;
using YegLens.Infrastructure.Persistence;
using YegLens.Infrastructure.Socrata;

var builder = WebApplication.CreateBuilder(args);

// —— Serilog
builder.Host.UseSerilog((context, config) =>
    config.ReadFrom.Configuration(context.Configuration)
          .Enrich.FromLogContext()
          .WriteTo.Console());

// —— Database
if (builder.Configuration.GetValue<bool>("UseInMemoryDatabase"))
{
    builder.Services.AddDbContext<YegLensDbContext>(options =>
        options.UseInMemoryDatabase("YegLensTestDb"));
}
else
{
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
            npgsql => npgsql.UseNetTopologySuite()
                            .MigrationsAssembly("YegLens.Api")));
}

// —— Redis
var useInMemory = builder.Configuration.GetValue<bool>("UseInMemoryDatabase");
if (!useInMemory)
{
    var redisConnection = builder.Configuration.GetConnectionString("redis")
        ?? builder.Configuration.GetValue<string>("Redis:ConnectionString")
        ?? "localhost:6379";
    var redisConfig = ConfigurationOptions.Parse(redisConnection);
    redisConfig.AbortOnConnectFail = false;
    redisConfig.ConnectTimeout = 5000;
    redisConfig.ClientName = "yeglens-api";
    builder.Services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConfig));
    builder.Services.AddSingleton<ICacheService, RedisCacheService>();
}
else
{
    builder.Services.AddSingleton<ICacheService>(new FakeCacheService());
}

builder.Services.AddSingleton<ICacheAsideService, CacheAsideService>();

// —— RabbitMQ
var rabbitHost = builder.Configuration.GetConnectionString("rabbitmq")
    ?? builder.Configuration.GetValue<string>("RabbitMQ:Host")
    ?? "localhost";
var rabbitUser = builder.Configuration.GetValue<string>("RabbitMQ:Username") ?? "";
var rabbitPass = builder.Configuration.GetValue<string>("RabbitMQ:Password") ?? "";
if (!useInMemory)
{
    builder.Services.AddSingleton<IMessageBus>(sp =>
    {
        var logger = sp.GetRequiredService<ILogger<RabbitMqMessageBus>>();
        var bus = new RabbitMqMessageBus(rabbitHost, rabbitUser, rabbitPass, logger);
        bus.DeclareTopologyAsync().GetAwaiter().GetResult();
        return bus;
    });
}
else
{
    builder.Services.AddSingleton<IMessageBus>(new FakeMessageBus());
}

// —— Socrata
builder.Services.AddHttpClient<ISocrataClient, SocrataClient>();

// —— Summary generator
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

// —— API
builder.Services.AddControllers();
builder.Services.AddProblemDetailsSupport();

// —— Rate limiting
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("api", context =>
        RateLimitPartition.GetFixedWindowLimiter("api",
            _ => new()
            {
                PermitLimit = 100,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = System.Threading.RateLimiting.QueueProcessingOrder.OldestFirst,
                QueueLimit = 10
            }));
});

// —— CORS
var allowedOrigins = builder.Configuration.GetValue<string>("CORS:AllowedOrigins")
    ?? "http://localhost:4200";
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(allowedOrigins.Split(','))
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// —— Health checks
var healthChecks = builder.Services.AddHealthChecks();
var yegLensConnectionString = builder.Configuration.GetConnectionString("YegLens");
if (!builder.Configuration.GetValue<bool>("UseInMemoryDatabase") &&
    !string.IsNullOrWhiteSpace(yegLensConnectionString))
{
    healthChecks.AddNpgSql(yegLensConnectionString, tags: new[] { "ready" });
}

if (!useInMemory)
{
    healthChecks.AddCheck<RedisHealthCheck>("redis", tags: new[] { "ready" });
    healthChecks.AddCheck<RabbitMqHealthCheck>("rabbitmq", tags: new[] { "ready" });
}

var app = builder.Build();

// —— Apply migrations and auto-seed dataset registry on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<YegLensDbContext>();
    if (builder.Configuration.GetValue<bool>("UseInMemoryDatabase"))
    {
        await db.Database.EnsureCreatedAsync();
    }
    else
    {
        await BaselineExistingEnsureCreatedDatabaseAsync(db);
        await db.Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<NpgsqlDataSource>().ReloadTypesAsync();
    }

    Npgsql.NpgsqlConnection.ClearAllPools();
    var registryEntries = DatasetRegistry.Entries.ToDictionary(entry => entry.Key, StringComparer.OrdinalIgnoreCase);
    var registryKeys = registryEntries.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
    var existingSources = await db.DataSources
        .ToListAsync();
    var updatedSources = 0;
    foreach (var source in existingSources.Where(source => registryEntries.ContainsKey(source.Key)))
    {
        if (source.SyncDefinitionFrom(registryEntries[source.Key]))
            updatedSources++;
    }

    var retiredSources = 0;
    foreach (var source in existingSources.Where(source => !registryKeys.Contains(source.Key) && source.Enabled))
    {
        source.Disable("Source removed from dataset registry");
        retiredSources++;
    }

    var existingKeys = existingSources.Select(source => source.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
    var missingSources = DatasetRegistry.Entries
        .Where(entry => !existingKeys.Contains(entry.Key))
        .ToList();

    if (missingSources.Count > 0 || retiredSources > 0 || updatedSources > 0)
    {
        db.DataSources.AddRange(missingSources);
        await db.SaveChangesAsync();
    }
}

app.UseProblemDetails();
app.UseSerilogRequestLogging();
app.UseCors();
app.UseRateLimiter();
app.MapControllers();
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

await app.RunAsync();

static async Task BaselineExistingEnsureCreatedDatabaseAsync(YegLensDbContext db)
{
    const string initialMigrationId = "20260719163534_InitialCreate";
    const string productVersion = "10.0.10";

    var connection = (NpgsqlConnection)db.Database.GetDbConnection();
    var shouldClose = connection.State != System.Data.ConnectionState.Open;
    if (shouldClose)
        await connection.OpenAsync();

    try
    {
        var historyExists = await ToRegclassExistsAsync(connection, "public.\"__EFMigrationsHistory\"");
        if (historyExists)
            return;

        var modelTables = db.Model.GetEntityTypes()
            .Select(entity => entity.GetTableName())
            .Where(tableName => !string.IsNullOrWhiteSpace(tableName))
            .Distinct()
            .OrderBy(tableName => tableName)
            .ToList();

        var existingTables = new List<string>();
        foreach (var tableName in modelTables)
        {
            if (await ToRegclassExistsAsync(connection, $"public.\"{tableName}\""))
                existingTables.Add(tableName!);
        }

        if (existingTables.Count == 0)
            return;

        if (existingTables.Count != modelTables.Count)
        {
            var missingTables = modelTables.Except(existingTables).ToList();
            throw new InvalidOperationException(
                "The database was created before migrations and does not match the current model. " +
                "Reset the local Aspire Postgres volume or create a manual migration for the old schema. " +
                $"Missing tables: {string.Join(", ", missingTables)}");
        }

        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE "__EFMigrationsHistory" (
                "MigrationId" character varying(150) NOT NULL,
                "ProductVersion" character varying(32) NOT NULL,
                CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
            );

            INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
            VALUES (@migrationId, @productVersion);
            """;
        command.Parameters.AddWithValue("migrationId", initialMigrationId);
        command.Parameters.AddWithValue("productVersion", productVersion);
        await command.ExecuteNonQueryAsync();
    }
    finally
    {
        if (shouldClose)
            await connection.CloseAsync();
    }
}

static async Task<bool> ToRegclassExistsAsync(NpgsqlConnection connection, string regclassName)
{
    await using var command = connection.CreateCommand();
    command.CommandText = "SELECT to_regclass(@regclassName) IS NOT NULL";
    command.Parameters.AddWithValue("regclassName", regclassName);
    return (bool)(await command.ExecuteScalarAsync() ?? false);
}

public partial class Program { }
