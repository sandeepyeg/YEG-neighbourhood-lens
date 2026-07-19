using System.Threading.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Serilog;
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
    builder.Services.AddDbContext<YegLensDbContext>(options =>
        options.UseNpgsql(
            builder.Configuration.GetConnectionString("YegLens"),
            npgsql => npgsql.UseNetTopologySuite()
                            .MigrationsAssembly("YegLens.Api")));
}

// —— Redis
var redisConnection = builder.Configuration.GetConnectionString("redis")
    ?? builder.Configuration.GetValue<string>("Redis:ConnectionString")
    ?? "localhost:6379";
builder.Services.AddSingleton<ICacheService>(_ => new RedisCacheService(redisConnection));

// —— RabbitMQ
var rabbitHost = builder.Configuration.GetConnectionString("rabbitmq")
    ?? builder.Configuration.GetValue<string>("RabbitMQ:Host")
    ?? "localhost";
var rabbitUser = builder.Configuration.GetValue<string>("RabbitMQ:Username") ?? "yeglens";
var rabbitPass = builder.Configuration.GetValue<string>("RabbitMQ:Password") ?? "yeglens_dev";
builder.Services.AddSingleton<IMessageBus>(_ => new RabbitMqMessageBus(rabbitHost, rabbitUser, rabbitPass));

// —— Socrata
builder.Services.AddHttpClient<ISocrataClient, SocrataClient>();

// —— Summary generator
var enableAi = builder.Configuration.GetValue<bool>("FeatureFlags:EnableAiSummaries");
if (enableAi)
{
    builder.Services.Configure<GeminiOptions>(builder.Configuration.GetSection("Gemini"));
    builder.Services.AddHttpClient<GeminiSummaryGenerator>(client =>
    {
        client.BaseAddress = new Uri("https://generativelanguage.googleapis.com/");
        var apiKey = builder.Configuration.GetValue<string>("Gemini:ApiKey");
        client.DefaultRequestHeaders.Add("x-goog-api-key", apiKey);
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
builder.Services.AddOpenApi();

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
builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("YegLens")!);

var app = builder.Build();

// —— Auto-seed dataset registry on startup
using (var scope = app.Services.CreateScope())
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

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseProblemDetails();
app.UseSerilogRequestLogging();
app.UseCors();
app.UseRateLimiter();
app.MapControllers();
app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");

await app.RunAsync();

public partial class Program { }
