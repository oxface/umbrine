using System.Security.Cryptography;
using System.Text.Json;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.InterviewContent;

/// <summary>Resolves authorized Criterion revisions; callers own transactions when locking sources.</summary>
internal sealed class InterviewContentSources(
    ICriteriaService criteria,
    HiringDefinitionLocks locks
)
{
    internal async Task<InterviewCriterionSource[]> ResolveAsync(
        InterviewContentDraft content,
        CancellationToken cancellationToken
    )
    {
        var sources = new List<InterviewCriterionSource>();
        foreach (var reference in content.Criteria)
        {
            var revision = await criteria.GetRevisionAsync(
                reference.CriterionSlug,
                reference.Revision,
                cancellationToken
            );
            sources.Add(
                new(
                    reference.CriterionSlug,
                    revision.Number,
                    revision.IsPublished,
                    revision.Content,
                    reference.LevelGuidance
                )
            );
        }

        return sources.ToArray();
    }

    internal Task LockAsync(InterviewContentDraft content, CancellationToken cancellationToken) =>
        locks.LockCriteriaForReadAsync(
            content.Criteria.Select(reference => reference.CriterionSlug),
            cancellationToken
        );

    internal static string Version(IReadOnlyList<InterviewCriterionSource> sources) =>
        Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(sources)));

    internal static void EnsurePublishable(IReadOnlyList<InterviewCriterionSource> sources)
    {
        if (sources.Any(source => !source.IsPublished))
            throw new HiringValidationException("hiring.content.unpublished-source");
        EnsureValidGuidance(sources);
    }

    internal static void EnsureValidGuidance(IReadOnlyList<InterviewCriterionSource> sources)
    {
        if (
            sources.Any(source =>
                source.LevelGuidance.Any(guidance =>
                    !source.Content.Levels.Any(level => level.Key == guidance.LevelKey)
                )
            )
        )
            throw new HiringValidationException("hiring.content.level-invalid");
    }
}
