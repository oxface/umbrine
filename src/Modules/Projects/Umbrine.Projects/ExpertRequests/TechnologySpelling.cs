using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.ExpertRequests;

internal static class TechnologySpelling
{
    internal static ExpertTechnologySuggestion[] Suggest(
        IEnumerable<(string Label, string Key)> entered,
        IReadOnlyList<string> labels
    )
    {
        var known = labels
            .Select(TechnologyTerms.Display)
            .OrderBy(label => label, StringComparer.OrdinalIgnoreCase)
            .ThenBy(label => label, StringComparer.Ordinal)
            .Select(label => (Label: label, Key: TechnologyTerms.Key(label)))
            .DistinctBy(term => term.Key)
            .Where(term => term.Key.Length >= 4)
            .ToArray();
        var knownKeys = known.Select(term => term.Key).ToHashSet();
        return entered
            .Where(term => !knownKeys.Contains(term.Key))
            .SelectMany(term =>
                known
                    .Where(candidate => IsSingleEdit(term.Key, candidate.Key))
                    .Take(3)
                    .Select(candidate => new ExpertTechnologySuggestion(
                        term.Label,
                        candidate.Label
                    ))
            )
            .ToArray();
    }

    private static bool IsSingleEdit(string entered, string known)
    {
        if (entered.Length > known.Length)
            (entered, known) = (known, entered);

        if (known.Length - entered.Length > 1)
            return false;

        var difference = 0;
        while (difference < entered.Length && entered[difference] == known[difference])
            difference++;

        if (entered.Length < known.Length)
            return entered.AsSpan(difference).SequenceEqual(known.AsSpan(difference + 1));

        if (difference == entered.Length)
            return false;

        return entered.AsSpan(difference + 1).SequenceEqual(known.AsSpan(difference + 1))
            || (
                difference + 1 < entered.Length
                && entered[difference] == known[difference + 1]
                && entered[difference + 1] == known[difference]
                && entered.AsSpan(difference + 2).SequenceEqual(known.AsSpan(difference + 2))
            );
    }
}
