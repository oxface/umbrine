using System.Globalization;
using System.Text;

namespace Umbrine.Hiring.Openings;

/// <summary>Derives a public alias while preserving the human's code exactly as entered.</summary>
internal static class OpeningCode
{
    internal static string? ToAlias(string code)
    {
        var text = new StringBuilder();
        foreach (var character in code.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                continue;
            if (char.IsAsciiLetterOrDigit(character))
                text.Append(char.ToLowerInvariant(character));
            else if (text.Length > 0 && text[^1] != '-')
                text.Append('-');
        }

        var alias = text.ToString().TrimEnd('-');
        if (alias.Length == 0)
            return null;
        // Generated addresses have a separate namespace so an alias cannot shadow one.
        if (alias.StartsWith("opening-", StringComparison.Ordinal) || alias is "new" or "create")
            alias = "code-" + alias;
        return alias[..Math.Min(alias.Length, 100)].TrimEnd('-');
    }
}
