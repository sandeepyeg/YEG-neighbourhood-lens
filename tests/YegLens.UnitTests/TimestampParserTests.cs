using YegLens.Infrastructure.Socrata;

namespace YegLens.UnitTests;

public class TimestampParserTests
{
    [Fact]
    public void ParseUnixTimestamp_Seconds_ReturnsCorrectDateTime()
    {
        // 2024-01-15T00:00:00Z in Unix seconds
        var result = TimestampParser.ParseUnixTimestamp(1705276800);
        
        Assert.NotNull(result);
        Assert.Equal(2024, result.Value.Year);
        Assert.Equal(1, result.Value.Month);
        Assert.Equal(15, result.Value.Day);
    }

    [Fact]
    public void ParseUnixTimestamp_Milliseconds_ReturnsCorrectDateTime()
    {
        // 2024-01-15T00:00:00Z in Unix milliseconds
        var result = TimestampParser.ParseUnixTimestamp(1705276800000);
        
        Assert.NotNull(result);
        Assert.Equal(2024, result.Value.Year);
        Assert.Equal(1, result.Value.Month);
        Assert.Equal(15, result.Value.Day);
    }

    [Fact]
    public void ParseUnixTimestamp_Null_ReturnsNull()
    {
        var result = TimestampParser.ParseUnixTimestamp(null);
        
        Assert.Null(result);
    }

    [Fact]
    public void ParseUnixTimestamp_Zero_ReturnsNull()
    {
        var result = TimestampParser.ParseUnixTimestamp(0);
        
        Assert.Null(result);
    }

    [Fact]
    public void ParseUnixTimestamp_Negative_ReturnsNull()
    {
        var result = TimestampParser.ParseUnixTimestamp(-1);
        
        Assert.Null(result);
    }

    [Fact]
    public void ParseUnixTimestamp_YearBefore2000_ReturnsNull()
    {
        // Jan 1, 1999 00:00:00 UTC = 915148800 seconds
        var result = TimestampParser.ParseUnixTimestamp(915148800);
        
        Assert.Null(result);
    }

    [Fact]
    public void ParseUnixTimestamp_FutureDate_ReturnsNull()
    {
        // 100 years from now
        var farFuture = DateTimeOffset.UtcNow.AddYears(100).ToUnixTimeSeconds();
        var result = TimestampParser.ParseUnixTimestamp(farFuture);
        
        Assert.Null(result);
    }

    [Fact]
    public void ParseUnixTimestamp_RecentDate_ReturnsValid()
    {
        // 2025-06-01T12:00:00Z = 1748786400 seconds
        var result = TimestampParser.ParseUnixTimestamp(1748786400);
        
        Assert.NotNull(result);
        Assert.True(result.Value.Year >= 2000);
        Assert.True(result.Value <= DateTimeOffset.UtcNow.AddDays(1));
    }

    [Fact]
    public void ParseUnixTimestamp_MillisecondThreshold_Boundary()
    {
        // 100_000_000_000 is the threshold — exactly at it, should be treated as milliseconds
        // That's ~5138-11-16 in seconds, so it should be classified as milliseconds
        // 100_000_000_000 ms = ~1973-03-03
        var result = TimestampParser.ParseUnixTimestamp(100_000_000_000);

        // Since 1973 < 2000, this gets rejected
        Assert.Null(result);
    }

    [Fact]
    public void ParseUnixTimestamp_ValidMillisecondsAboveThreshold()
    {
        // 1705276800000 ms (2024-01-15) is above threshold, valid
        var result = TimestampParser.ParseUnixTimestamp(1705276800000);
        
        Assert.NotNull(result);
        Assert.Equal(2024, result.Value.Year);
    }
}
