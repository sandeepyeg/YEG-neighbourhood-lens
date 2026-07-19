// YEG Neighbourhood Lens — .NET Aspire AppHost
// ─────────────────────────────────────────────
// Start everything: dotnet run --project apps/apphost/YegLens.AppHost.csproj
// Then open the Aspire Dashboard URL printed in the console.

var builder = DistributedApplication.CreateBuilder(args);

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

string GetLocalValue(string key, string fallback = "") =>
    envVars.GetValueOrDefault(key) ?? Environment.GetEnvironmentVariable(key) ?? fallback;

var postgresUsername = builder.AddParameter("postgresUsername", GetLocalValue("POSTGRES_USER", "postgres"));
var postgresPasswordValue = GetLocalValue("POSTGRES_PASSWORD");
var postgresPassword = string.IsNullOrWhiteSpace(postgresPasswordValue)
    ? builder.AddParameter("postgresPassword", secret: true)
    : builder.AddParameter("postgresPassword", postgresPasswordValue, secret: true);

var rabbitUsername = builder.AddParameter("rabbitUsername", GetLocalValue("RABBITMQ_USERNAME", "guest"));
var rabbitPasswordValue = GetLocalValue("RABBITMQ_PASSWORD");
var rabbitPassword = string.IsNullOrWhiteSpace(rabbitPasswordValue)
    ? builder.AddParameter("rabbitPassword", secret: true)
    : builder.AddParameter("rabbitPassword", rabbitPasswordValue, secret: true);

// ── Infrastructure containers ──────────────────────────────────────────────

var postgres = builder
    .AddPostgres("postgres", userName: postgresUsername, password: postgresPassword)
    .WithImage("postgis/postgis")
    .WithImageTag("16-3.4")
    .WithDataVolume("yeglens-postgres-data-v2");

var yeglensDb = postgres.AddDatabase("YegLens", "yeglens");

// Redis cache (official Aspire integration, auto-configures connection string)
var redis = builder
    .AddRedis("redis");

// RabbitMQ message broker (official Aspire integration)
var rabbit = builder
    .AddRabbitMQ("rabbitmq", userName: rabbitUsername, password: rabbitPassword)
    .WithManagementPlugin(port: 15672);

// ── .NET Projects ──────────────────────────────────────────────────────────

var geminiKey = envVars.GetValueOrDefault("GEMINI_API_KEY") ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? "";
var geminiPrimaryModelName = envVars.GetValueOrDefault("GEMINI_PRIMARY_MODEL_NAME") ?? Environment.GetEnvironmentVariable("GEMINI_PRIMARY_MODEL_NAME") ?? "";
var geminiFallbackModelName = envVars.GetValueOrDefault("GEMINI_FALLBACK_MODEL_NAME") ?? Environment.GetEnvironmentVariable("GEMINI_FALLBACK_MODEL_NAME") ?? "";
var geminiPremiumModelName = envVars.GetValueOrDefault("GEMINI_PREMIUM_MODEL_NAME") ?? Environment.GetEnvironmentVariable("GEMINI_PREMIUM_MODEL_NAME") ?? "";
var enableSummaries = envVars.GetValueOrDefault("ENABLE_AI_SUMMARIES") ?? Environment.GetEnvironmentVariable("ENABLE_AI_SUMMARIES") ?? "false";
var useFixtureData = envVars.GetValueOrDefault("USE_FIXTURE_DATA") ?? Environment.GetEnvironmentVariable("USE_FIXTURE_DATA") ?? "false";
var limitDevImports = envVars.GetValueOrDefault("LIMIT_DEV_IMPORTS") ?? Environment.GetEnvironmentVariable("LIMIT_DEV_IMPORTS") ?? "false";

var api = builder
    .AddProject<Projects.YegLens_Api>("api")
    .WithReference(yeglensDb)
    .WithEnvironment("Gemini__ApiKey", geminiKey)
    .WithEnvironment("Gemini__PrimaryModelName", geminiPrimaryModelName)
    .WithEnvironment("Gemini__FallbackModelName", geminiFallbackModelName)
    .WithEnvironment("Gemini__PremiumModelName", geminiPremiumModelName)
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
    .WithReference(yeglensDb)
    .WithEnvironment("Gemini__ApiKey", geminiKey)
    .WithEnvironment("Gemini__PrimaryModelName", geminiPrimaryModelName)
    .WithEnvironment("Gemini__FallbackModelName", geminiFallbackModelName)
    .WithEnvironment("Gemini__PremiumModelName", geminiPremiumModelName)
    .WithEnvironment("FeatureFlags__EnableAiSummaries", enableSummaries)
    .WithEnvironment("FeatureFlags__UseFixtureData", useFixtureData)
    .WithEnvironment("LIMIT_DEV_IMPORTS", limitDevImports)
    .WithReference(redis)
    .WithReference(rabbit)
    .WaitFor(postgres)
    .WaitFor(redis)
    .WaitFor(rabbit);

// ── Angular frontend ───────────────────────────────────────────────────────
// Aspire.Hosting.NodeJs hasn't reached v13 yet, so launch via executable.
var webDir = Path.Combine(builder.AppHostDirectory, "..", "..", "apps", "web");

builder
    .AddExecutable("web", "npm", webDir, "start")
    .WithHttpEndpoint(port: 4200, name: "http", isProxied: false)
    .WaitFor(api);

// ── Run ────────────────────────────────────────────────────────────────────
await builder.Build().RunAsync();
