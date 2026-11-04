using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.InterviewContent;

/// <summary>Loads permitted same-criterion library context and only the current author's exclusions.</summary>
/// <remarks>Rejects oversized context instead of silently dropping rejected or existing content.</remarks>
internal sealed class InterviewContentLibraryContext(
    HiringDbContext db,
    InterviewContentAuthorization authorization
)
{
    internal async Task<InterviewContentAvoidanceContext> ReadAsync(
        IReadOnlyList<InterviewCriterionSource> sources,
        Guid? editingItemId,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewContentAsync(cancellationToken);
        var slugs = sources.Select(x => x.CriterionSlug).ToArray();
        var entries = await (
            from item in db.InterviewContent.AsNoTracking()
            join revision in db.InterviewContentRevisions.AsNoTracking()
                on new
                {
                    ItemId = item.Id,
                    Number = item.DraftNumber ?? item.PublishedNumber,
                } equals new { revision.ItemId, Number = (int?)revision.Number }
            where
                item.Id != editingItemId
                && revision.Criteria.Any(reference => slugs.Contains(reference.CriterionSlug))
            orderby item.Id
            select new
            {
                item.Slug,
                item.IsArchived,
                Revision = revision,
            }
        )
            .Take(201)
            .ToArrayAsync(cancellationToken);
        var excluded = await db
            .InterviewContentExclusions.AsNoTracking()
            .Where(x =>
                x.OwnerId == authorization.CurrentUserId
                && (editingItemId == null || x.ItemId != editingItemId)
                && x.Criteria.Any(reference => slugs.Contains(reference.CriterionSlug))
            )
            .OrderBy(x => x.Id)
            .Take(201)
            .ToArrayAsync(cancellationToken);
        if (entries.Length > 200 || excluded.Length > 200)
            throw new HiringValidationException("hiring.assistance.input-too-long");
        return new(
            entries
                .Select(x => new InterviewContentLibraryEntry(
                    x.Slug,
                    x.Revision.ToProposal(),
                    x.IsArchived
                ))
                .ToArray(),
            excluded.Select(x => x.ToDetail()).ToArray()
        );
    }

    internal static string Version(
        IReadOnlyList<InterviewCriterionSource> sources,
        InterviewContentAvoidanceContext library
    ) =>
        Convert.ToHexStringLower(
            System.Security.Cryptography.SHA256.HashData(
                JsonSerializer.SerializeToUtf8Bytes(
                    new { sources, library },
                    JsonSerializerOptions.Web
                )
            )
        );
}
