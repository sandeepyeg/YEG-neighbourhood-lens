using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Web;
using Microsoft.Extensions.Logging;
using YegLens.Application.Interfaces;

namespace YegLens.Infrastructure.Socrata;

public class SocrataClient : ISocrataClient
{
    private readonly HttpClient _http;
    private readonly ILogger<SocrataClient> _logger;
    private static readonly JsonSerializerOptions SocrataJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public SocrataClient(HttpClient http, ILogger<SocrataClient> logger)
    {
        _http = http;
        _http.BaseAddress = new Uri("https://data.edmonton.ca/");
        
        // Add User-Agent to avoid getting blocked or tarpitted by Socrata CDN
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("YEGNeighbourhoodLens/1.0 (dotnet; contact: developer@yeglens.local)");
        
        var appToken = Environment.GetEnvironmentVariable("SOCRATA_APP_TOKEN") ?? Environment.GetEnvironmentVariable("Socrata__AppToken");
        if (!string.IsNullOrWhiteSpace(appToken))
        {
            _http.DefaultRequestHeaders.Add("X-App-Token", appToken);
        }
        
        _logger = logger;
    }

    public async Task<SocrataMetadata> GetMetadataAsync(string datasetId, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Fetching metadata for dataset {DatasetId}", datasetId);

        var response = await _http.GetFromJsonAsync<SocrataMetadataResponse>(
            $"api/views/{datasetId}",
            SocrataJsonOptions,
            cancellationToken);

        if (response == null)
            throw new InvalidOperationException($"Failed to fetch metadata for dataset {datasetId}");

        return new SocrataMetadata(
            response.Id,
            response.Name,
            response.RowsUpdatedAt,
            response.Columns.Select(c => new SocrataColumn(c.FieldName, c.Name, c.DataTypeName)).ToList());
    }

    public async IAsyncEnumerable<string> GetRowsAsync(
        string datasetId,
        int pageSize = 1000,
        [EnumeratorCancellation] CancellationToken cancellationToken = default,
        string? query = null)
    {
        var offset = 0;
        while (!cancellationToken.IsCancellationRequested)
        {
            var queryString = HttpUtility.ParseQueryString(string.Empty);
            queryString["$limit"] = pageSize.ToString();
            queryString["$offset"] = offset.ToString();

            if (!string.IsNullOrWhiteSpace(query))
            {
                var filters = HttpUtility.ParseQueryString(query.TrimStart('?'));
                foreach (var key in filters.AllKeys.Where(k => k != null))
                {
                    queryString[key!] = filters[key];
                }
            }

            if (string.IsNullOrWhiteSpace(queryString["$select"]))
            {
                queryString["$order"] = ":id";
            }

            var url = $"resource/{datasetId}.json?{queryString}";
            _logger.LogDebug("Fetching {Url}", url);

            var response = await _http.GetStringAsync(url, cancellationToken);
            var trimmed = response.Trim();
            if (string.IsNullOrWhiteSpace(trimmed) || trimmed == "[]")
                yield break;

            yield return response;
            offset += pageSize;
        }
    }

    public async Task<string> GetGeoJsonAsync(string datasetId, CancellationToken cancellationToken)
    {
        var url = $"resource/{datasetId}.geojson";
        _logger.LogInformation("Fetching GeoJSON from {Url}", url);
        return await _http.GetStringAsync(url, cancellationToken);
    }

    private record SocrataMetadataResponse(
        string Id,
        string Name,
        long RowsUpdatedAt,
        SocrataColumnResponse[] Columns);

    private record SocrataColumnResponse(
        string FieldName,
        string Name,
        string DataTypeName);
}
