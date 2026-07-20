using YegLens.Application.Interfaces;

namespace YegLens.UnitTests;

public class CacheKeyTests
{
    [Fact]
    public void NormalizeBbox_RoundsTo4DecimalPlaces()
    {
        var result = CacheKeys.NormalizeBbox(-113.543219d, 53.546787d, -113.498763d, 53.561234d);
        Assert.Equal("-113.5432:53.5468:-113.4988:53.5612", result);
    }

    [Fact]
    public void MapLayer_WithoutBbox_ReturnsAllKey()
    {
        var key = CacheKeys.MapLayer("recreation");
        Assert.Equal("map:recreation:all:v1", key);
    }

    [Fact]
    public void MapLayer_WithBbox_ReturnsBboxKey()
    {
        var bboxKey = CacheKeys.NormalizeBbox(-113.5, 53.5, -113.4, 53.6);
        var key = CacheKeys.MapLayer("recreation", bboxKey);
        Assert.Equal("map:recreation:bbox:-113.5:53.5:-113.4:53.6:v1", key);
    }

    [Fact]
    public void NeighbourhoodSection_IncludesSlugAndSection()
    {
        var key = CacheKeys.NeighbourhoodSection("garneau", "overview");
        Assert.Equal("neighbourhood:garneau:section:overview:v1", key);
    }

    [Fact]
    public void NeighbourhoodDetail_IncludesSlug()
    {
        var key = CacheKeys.NeighbourhoodDetail("garneau");
        Assert.Equal("neighbourhood:garneau:detail:v1", key);
    }

    [Fact]
    public void NeighbourhoodSearch_NormalizesQuery()
    {
        var key = CacheKeys.NeighbourhoodSearch("  GaRNeAu  ");
        Assert.Equal("neighbourhood:search:garneau:v1", key);
    }
}
