// YEG Neighbourhood Lens — .NET Aspire AppHost
// ─────────────────────────────────────────────
// Start everything: dotnet run --project apps/apphost/YegLens.AppHost.csproj
// Then open the Aspire Dashboard URL printed in the console.

var builder = DistributedApplication.CreateBuilder(args);

// ── Infrastructure containers ──────────────────────────────────────────────

// PostGIS (Postgres + spatial extensions).
// No official Aspire package for PostGIS, so we use the raw container API.
// Connection string is injected manually via environment variables below.
var postgres = builder
    .AddContainer("postgres", "postgis/postgis", "16-3.4")
    .WithEnvironment("POSTGRES_DB", "yeglens")
    .WithEnvironment("POSTGRES_USER", "yeglens")
    .WithEnvironment("POSTGRES_PASSWORD", "yeglens_dev")
    .WithVolume("yeglens-postgres-data", "/var/lib/postgresql/data")
    .WithEndpoint(port: 5432, targetPort: 5432, name: "db", scheme: "tcp");

// Redis cache (official Aspire integration, auto-configures connection string)
var redis = builder
    .AddRedis("redis");

// RabbitMQ message broker (official Aspire integration)
var rabbit = builder
    .AddRabbitMQ("rabbitmq", password: builder.AddParameter("rabbitPassword", "yeglens_dev", secret: true))
    .WithManagementPlugin(port: 15672);

// ── .NET Projects ──────────────────────────────────────────────────────────

// PostGIS connection string (manually constructed because PostGIS isn't
// a first-class Aspire resource and can't use .WithReference() sugar)
// Load .env file from root
var envPath = Path.Combine(builder.AppHostDirectory, "..", "..", ".env");
var envVars = new Dictionary<string, string>();
if (File.Exists(envPath))
{
    foreach (var line in File.ReadAllLines(envPath))
    {
        var trimmed = line.Trim();
        if (string.IsNullOrWhiteSpace(trimmed) || trimmed.StartsWith("#")) continue;
        var idx = trimmed.IndexOf('=');
        if (idx <= 0) continue;
        var key = trimmed.Substring(0, idx).Trim();
        var val = trimmed.Substring(idx + 1).Trim();
        if (val.StartsWith("\"") && val.EndsWith("\"")) val = val.Substring(1, val.Length - 2);
        else if (val.StartsWith("'") && val.EndsWith("'")) val = val.Substring(1, val.Length - 2);
        envVars[key] = val;
    }
}

var geminiKey = envVars.GetValueOrDefault("GEMINI_API_KEY") ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? "";
var enableSummaries = envVars.GetValueOrDefault("ENABLE_AI_SUMMARIES") ?? Environment.GetEnvironmentVariable("ENABLE_AI_SUMMARIES") ?? "false";
var useFixtureData = envVars.GetValueOrDefault("USE_FIXTURE_DATA") ?? Environment.GetEnvironmentVariable("USE_FIXTURE_DATA") ?? "false";
var limitDevImports = envVars.GetValueOrDefault("LIMIT_DEV_IMPORTS") ?? Environment.GetEnvironmentVariable("LIMIT_DEV_IMPORTS") ?? "false";

const string pgConnectionString =
    "Host=localhost;Database=yeglens;Username=yeglens;Password=yeglens_dev";

var api = builder
    .AddProject<Projects.YegLens_Api>("api")
    .WithEnvironment("ConnectionStrings__YegLens", pgConnectionString)
    .WithEnvironment("Gemini__ApiKey", geminiKey)
    .WithEnvironment("FeatureFlags__EnableAiSummaries", enableSummaries)
    .WithEnvironment("FeatureFlags__UseFixtureData", useFixtureData)
    .WithReference(redis)
    .WithReference(rabbit)
    .WaitFor(postgres)
    .WaitFor(redis)
    .WaitFor(rabbit);

// Worker runs after API is healthy to ensure DB is seeded first
builder
    .AddProject<Projects.YegLens_Worker>("worker")
    .WithEnvironment("ConnectionStrings__YegLens", pgConnectionString)
    .WithEnvironment("FeatureFlags__UseFixtureData", useFixtureData)
    .WithEnvironment("LIMIT_DEV_IMPORTS", limitDevImports)
    .WithReference(redis)
    .WithReference(rabbit)
    .WaitFor(postgres)
    .WaitFor(redis)
    .WaitFor(rabbit)
    .WaitFor(api);

// ── Angular frontend ───────────────────────────────────────────────────────
// Aspire.Hosting.NodeJs hasn't reached v13 yet, so launch via executable.
var webDir = Path.Combine(builder.AppHostDirectory, "..", "..", "apps", "web");

builder
    .AddExecutable("web", "npm", webDir, "start")
    .WithHttpEndpoint(port: 4200, name: "http", isProxied: false)
    .WaitFor(api);

// ── Run ────────────────────────────────────────────────────────────────────
await builder.Build().RunAsync();
