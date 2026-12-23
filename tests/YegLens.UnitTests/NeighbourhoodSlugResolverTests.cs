using YegLens.Application.Services;

namespace YegLens.UnitTests;

public class NeighbourhoodSlugResolverTests
{
    [Fact]
    public void GenerateSlug_RemovesDiacriticsWithoutDroppingLetters()
    {
        Assert.Equal("wihkwentowin", NeighbourhoodSlugResolver.GenerateSlug("WÎHKWÊNTÔWIN"));
    }

    [Theory]
    [InlineData("oliver", "wihkwentowin")]
    [InlineData("OLIVER", "wihkwentowin")]
    [InlineData("whkwntwin", "wihkwentowin")]
    [InlineData("garneau", "garneau")]
    public void Resolve_MapsLegacySlugsToCanonicalSlug(string input, string expected)
    {
        Assert.Equal(expected, NeighbourhoodSlugResolver.Resolve(input));
    }

    [Fact]
    public void ResolveAlias_ReturnsCanonicalTargetForLegacyNames()
    {
        Assert.Equal("wihkwentowin", NeighbourhoodSlugResolver.ResolveAlias("Oliver"));
        Assert.Null(NeighbourhoodSlugResolver.ResolveAlias("garneau"));
    }
}
