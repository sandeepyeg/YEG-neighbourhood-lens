using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.CircuitBreaker;
using YegLens.Application.Interfaces;

namespace YegLens.Infrastructure.Data;

public class GeminiSummaryGenerator : INeighbourhoodSummaryGenerator
{
    private readonly HttpClient _http;
    private readonly ILogger<GeminiSummaryGenerator> _logger;
    private readonly GeminiOptions _options;
    private bool _useDeterministicOnly;
    private static readonly AsyncCircuitBreakerPolicy _circuitBreaker = Policy
        .Handle<Exception>()
        .CircuitBreakerAsync(5, TimeSpan.FromMinutes(2));

    private const string SystemPrompt = """
        You are a data analyst summarizing Edmonton neighbourhood metrics for homebuyers.

        Rules:
        - Use ONLY the data provided. Never invent facts.
        - Never infer crime, safety, or resident demographics.
        - Never make financial predictions or recommend buying/selling.
        - Never call a neighbourhood "good" or "bad."
        - Mention any missing data explicitly.
        - Use simple Canadian English.
        - Keep the overview under 80 words.
        - Return ONLY valid JSON matching the schema.

        Schema:
        {
          "overview": "string",
          "strengths": ["string"],
          "tradeoffs": ["string"],
          "recentChanges": ["string"],
          "verificationItems": ["string"],
          "dataLimitations": "string"
        }
        """;

    public GeminiSummaryGenerator(HttpClient http, IOptions<GeminiOptions> options, ILogger<GeminiSummaryGenerator> logger)
    {
        _http = http;
        _logger = logger;
        _options = options.Value;
    }

    public async Task<NeighbourhoodSummaryResult> GenerateAsync(
        NeighbourhoodSummaryInput input, CancellationToken cancellationToken)
    {
        if (_useDeterministicOnly)
        {
            return await GenerateDeterministicAsync(input, cancellationToken);
        }

        return await _circuitBreaker.ExecuteAsync(async () =>
        {
            Exception? lastException = null;
            foreach (var modelName in BuildModelPlan(input))
            {
                try
                {
                    return await GenerateWithModelAsync(modelName, input, cancellationToken);
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    lastException = ex;
                    _logger.LogWarning("Gemini summary generation failed with model {ModelName}; trying next configured model. {Error}",
                        modelName, ex.Message);
                }
            }

            if (lastException == null)
            {
                _logger.LogWarning("No Gemini summary models are configured; using deterministic summary.");
            }
            else
            {
                _useDeterministicOnly = true;
                _logger.LogWarning("All Gemini summary models failed; using deterministic summaries for the rest of this run. {Error}",
                    lastException.Message);
            }

            return await GenerateDeterministicAsync(input, cancellationToken);
        });
    }

    private static Task<NeighbourhoodSummaryResult> GenerateDeterministicAsync(
        NeighbourhoodSummaryInput input,
        CancellationToken cancellationToken) =>
        new DeterministicNeighbourhoodSummaryGenerator().GenerateAsync(input, cancellationToken);

    private async Task<NeighbourhoodSummaryResult> GenerateWithModelAsync(
        string modelName,
        NeighbourhoodSummaryInput input,
        CancellationToken cancellationToken)
    {
        var payload = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[]
                    {
                        new { text = SystemPrompt },
                        new { text = JsonSerializer.Serialize(input, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }) }
                    }
                }
            },
            generationConfig = new
            {
                temperature = 0.2,
                maxOutputTokens = 500,
                responseMimeType = "application/json"
            }
        };

        var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        var response = await _http.PostAsync(
            $"v1beta/models/{modelName}:generateContent",
            content, cancellationToken);

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        _logger.LogDebug("Gemini response from {ModelName}: {Response}", modelName, json);

        return ParseResponse(json);
    }

    private IReadOnlyList<string> BuildModelPlan(NeighbourhoodSummaryInput input)
    {
        var primary = FirstConfigured(_options.PrimaryModelName, _options.ModelName, "gemini-3.1-flash-lite");
        var fallback = FirstConfigured(_options.FallbackModelName, "gemma-4-31b-it");
        var premium = FirstConfigured(_options.PremiumModelName, "gemini-3.5-flash");

        var models = IsDifficultSummary(input)
            ? new[] { premium, primary, fallback }
            : new[] { primary, fallback, premium };

        return models
            .Where(model => !string.IsNullOrWhiteSpace(model))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static string FirstConfigured(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)) ?? "";

    private static bool IsDifficultSummary(NeighbourhoodSummaryInput input) =>
        input.Housing.MedianAssessment <= 0 ||
        input.Housing.MedianYearBuilt <= 0 ||
        input.Disruptions.Active > 0 ||
        input.ServiceRequests.Count >= 5 ||
        input.Development.Trend.Equals("increasing", StringComparison.OrdinalIgnoreCase);

    private static NeighbourhoodSummaryResult ParseResponse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var text = doc.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString()!;

        using var resultDoc = JsonDocument.Parse(text);
        var root = resultDoc.RootElement;

        return new NeighbourhoodSummaryResult(
            root.GetProperty("overview").GetString()!,
            root.GetProperty("strengths").EnumerateArray().Select(s => s.GetString()!).ToArray(),
            root.GetProperty("tradeoffs").EnumerateArray().Select(s => s.GetString()!).ToArray(),
            root.TryGetProperty("recentChanges", out var rc) ? rc.EnumerateArray().Select(s => s.GetString()!).ToArray() : Array.Empty<string>(),
            root.TryGetProperty("verificationItems", out var vi) ? vi.EnumerateArray().Select(s => s.GetString()!).ToArray() : Array.Empty<string>(),
            root.GetProperty("dataLimitations").GetString()!,
            true);
    }
}

public class GeminiOptions
{
    public string ApiKey { get; set; } = "";
    public string ModelName { get; set; } = "";
    public string PrimaryModelName { get; set; } = "gemini-3.1-flash-lite";
    public string FallbackModelName { get; set; } = "gemma-4-31b-it";
    public string PremiumModelName { get; set; } = "gemini-3.5-flash";
}
