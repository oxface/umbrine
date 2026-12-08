using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Roadmaps;

internal static class ProgressEvidence
{
    // The citations an assessment or coverage item may use: each supplied evidence item, and the
    // progress note only when something was written. Human findings and model output share it.
    internal static IEnumerable<string> Keys(IEnumerable<RoadmapProgressEntry> progress) =>
        progress.SelectMany(entry =>
            Enumerable
                .Range(0, entry.Evidence.Count)
                .Select(index => $"{entry.Key}:{index}")
                .Concat(
                    string.IsNullOrWhiteSpace(entry.Notes)
                        ? Enumerable.Empty<string>()
                        : [$"{entry.Key}:notes"]
                )
        );
}
