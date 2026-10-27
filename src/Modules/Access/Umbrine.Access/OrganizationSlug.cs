using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Umbrine.Access.Contracts;

namespace Umbrine.Access;

internal static partial class OrganizationSlug
{
    internal static string Normalize(string value) =>
        TryNormalize(value)
        ?? throw new AccessValidationException(
            "Use 1–63 lowercase letters, numbers and single hyphens for the organization address. New, create and settings are reserved."
        );

    internal static string? TryNormalize(string? value)
    {
        var slug = value?.Trim().ToLowerInvariant();
        return
            slug is { Length: > 0 and <= 63 }
            && Pattern().IsMatch(slug)
            && slug is not ("new" or "create" or "settings")
            ? slug
            : null;
    }

    internal static string FromName(string name)
    {
        var text = new StringBuilder();
        foreach (var character in name.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                continue;

            if (char.IsAsciiLetterOrDigit(character))
                text.Append(char.ToLowerInvariant(character));
            else if (text.Length > 0 && text[^1] != '-')
                text.Append('-');
        }

        var slug = text.ToString().TrimEnd('-');
        slug = slug[..Math.Min(slug.Length, 63)].TrimEnd('-');
        if (slug.Length == 0)
            return "organization";

        return TryNormalize(slug)
            ?? $"organization-{slug[..Math.Min(slug.Length, 50)].TrimEnd('-')}";
    }

    internal static string WithSuffix(string slug) =>
        $"{slug[..Math.Min(slug.Length, 54)].TrimEnd('-')}-{Guid.NewGuid().ToString("N")[..8]}";

    [GeneratedRegex(
        "^[a-z0-9]+(-[a-z0-9]+)*$",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking
    )]
    private static partial Regex Pattern();
}
