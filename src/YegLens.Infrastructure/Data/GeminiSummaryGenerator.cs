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
    private readonly string _modelName;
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
        _modelName = options.Value.ModelName ?? "gemini-2.0-flash";
    }

    public async Task<NeighbourhoodSummaryResult> GenerateAsync(
        NeighbourhoodSummaryInput input, CancellationToken cancellationToken)
    {
        return await _circuitBreaker.ExecuteAsync(async () =>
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
                $"v1beta/models/{_modelName}:generateContent",
                content, cancellationToken);

            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogDebug("Gemini response: {Response}", json);

            var result = ParseResponse(json);
            return result;
        });
    }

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
    public string ModelName { get; set; } = "gemini-2.0-flash";
}
