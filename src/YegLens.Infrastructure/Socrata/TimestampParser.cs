using Microsoft.Extensions.Logging;

namespace YegLens.Infrastructure.Socrata;

public static class TimestampParser
{
    private const long MillisecondThreshold = 100_000_000_000;

    public static DateTimeOffset? ParseUnixTimestamp(long? value, string? datasetId = null, ILogger? logger = null)
    {
        if (value is null or <= 0)
        {
            LogRejection(datasetId, value, "null or non-positive", logger);
            return null;
        }

        try
        {
            DateTimeOffset parsed = value >= MillisecondThreshold
                ? DateTimeOffset.FromUnixTimeMilliseconds(value.Value)
                : DateTimeOffset.FromUnixTimeSeconds(value.Value);

            if (parsed.Year < 2000)
            {
                LogRejection(datasetId, value, $"year {parsed.Year} < 2000", logger);
                return null;
            }

            if (parsed > DateTimeOffset.UtcNow.AddDays(1))
            {
                LogRejection(datasetId, value, $"future date {parsed:O}", logger);
                return null;
            }

            return parsed;
        }
        catch (Exception ex)
        {
            LogRejection(datasetId, value, $"parse error: {ex.Message}", logger);
            return null;
        }
    }

    private static void LogRejection(string? datasetId, long? value, string reason, ILogger? logger)
    {
        logger?.LogWarning("Dataset {DatasetId}: rejected timestamp {RawValue} — {Reason}",
            datasetId ?? "unknown", value, reason);
    }
}
