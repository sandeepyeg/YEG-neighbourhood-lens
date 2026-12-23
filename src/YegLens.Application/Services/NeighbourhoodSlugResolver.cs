using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace YegLens.Application.Services;

public static class NeighbourhoodSlugResolver
{
    // Legacy slugs that may still appear in bookmarks, external links and older cached data.
    private static readonly Dictionary<string, string> LegacyAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["oliver"] = "wihkwentowin",
        ["whkwntwin"] = "wihkwentowin"
    };

    public static string Resolve(string slug)
    {
        var normalized = slug.Trim().ToLowerInvariant();
        return LegacyAliases.GetValueOrDefault(normalized) ?? normalized;
    }

    public static string? ResolveAlias(string value)
    {
        var normalized = value.Trim().ToLowerInvariant();
        return LegacyAliases.GetValueOrDefault(normalized);
    }

    public static string GenerateSlug(string name)
    {
        var decomposed = name.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                builder.Append(character);
        }

        var slug = builder.ToString().ToLowerInvariant();
        slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");
        slug = Regex.Replace(slug, @"\s+", "-");
        slug = Regex.Replace(slug, @"-+", "-");
        return slug.Trim('-');
    }
}
