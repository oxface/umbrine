using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Growth.Auditing;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;

namespace Umbrine.Growth.Framework;

internal sealed class TargetProfiles(
    GrowthDbContext db,
    FrameworkAuthorization authorization,
    GrowthAudit audit,
    TimeProvider clock
) : ITargetProfiles
{
    public async Task<PagedResult<TargetProfileSummary>> ListAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken,
        string? state = null,
        string? sort = null,
        bool descending = false
    )
    {
        await authorization.EnsureCanViewFrameworkAsync(cancellationToken);
        var offset = page.Offset;
        var query =
            from profile in db.Profiles.AsNoTracking()
            join revision in db.ProfileRevisions.AsNoTracking()
                on new
                {
                    ProfileId = profile.Id,
                    Number = profile.DraftNumber ?? profile.PublishedNumber,
                } equals new { revision.ProfileId, Number = (int?)revision.Number }
            select new
            {
                profile.Slug,
                revision.Name,
                HasDraft = profile.DraftNumber != null,
                PublishedRevision = profile.PublishedNumber,
            };
        if (state == "draft")
            query = query.Where(x => x.HasDraft);
        else if (state == "published")
            query = query.Where(x => x.PublishedRevision != null);
        else if (!string.IsNullOrEmpty(state))
            throw new GrowthValidationException("collection.state.invalid");

        if (!string.IsNullOrWhiteSpace(search))
        {
            if (search.Length > 200)
                throw new GrowthValidationException("collection.search.too-long");
            var pattern =
                "%"
                + search
                    .Trim()
                    .Replace("\\", "\\\\", StringComparison.Ordinal)
                    .Replace("%", "\\%", StringComparison.Ordinal)
                    .Replace("_", "\\_", StringComparison.Ordinal)
                + "%";
            query = query.Where(x => EF.Functions.ILike(x.Name, pattern, "\\"));
        }

        var total = await query.CountAsync(cancellationToken);
        var ordered = sort switch
        {
            null or "" or "name" => descending
                ? query.OrderByDescending(x => x.Name)
                : query.OrderBy(x => x.Name),
            "published" => descending
                ? query.OrderByDescending(x => x.PublishedRevision)
                : query.OrderBy(x => x.PublishedRevision),
            _ => throw new GrowthValidationException("collection.sort.invalid"),
        };
        var rows = await ordered
            .ThenBy(x => x.Slug)
            .Skip(offset)
            .Take(page.PageSize)
            .Select(x => new TargetProfileSummary(x.Slug, x.Name, x.HasDraft, x.PublishedRevision))
            .ToArrayAsync(cancellationToken);
        return new(rows, page.PageIndex, page.PageSize, total);
    }

    public async Task<TargetProfileDetail> CreateAsync(CancellationToken cancellationToken)
    {
        await authorization.EnsureCanMaintainFrameworkAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var profile = TargetProfile.Create(db.RequiredOrganization, clock.GetUtcNow());
        var revision = TargetProfileRevisionRow.Create(
            profile,
            1,
            new("", "", []),
            sourceText: "",
            new Dictionary<string, Guid>()
        );
        db.Profiles.Add(profile);
        db.ProfileRevisions.Add(revision);
        audit.Stage(
            "target-profile",
            profile.Id,
            profile.Version,
            "target-profile.created",
            revision.ToDetail()
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetProfileDetailAsync(profile, cancellationToken);
    }

    public async Task<TargetProfileDetail> GetAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewFrameworkAsync(cancellationToken);
        return await GetProfileDetailAsync(
            await GetRequiredProfileAsync(slug, cancellationToken),
            cancellationToken
        );
    }

    public async Task<TargetProfileRevision> GetRevisionAsync(
        string slug,
        int number,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewFrameworkAsync(cancellationToken);
        var profile = await GetRequiredProfileAsync(slug, cancellationToken);
        var revision = await db
            .ProfileRevisions.AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.ProfileId == profile.Id && x.Number == number,
                cancellationToken
            )
            ?? throw new GrowthNotFoundException();
        return revision.ToDetail();
    }

    public async Task<TargetProfileDetail> SaveDraftAsync(
        string slug,
        SaveTargetProfileDraft request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var result = await SaveDraftCoreAsync(slug, request, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    /// <summary>Saves and flushes an authorized draft in the caller's transaction without publishing or committing.</summary>
    internal async Task<TargetProfileDetail> SaveDraftCoreAsync(
        string slug,
        SaveTargetProfileDraft request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainFrameworkAsync(cancellationToken);
        FrameworkRules.ValidateProfile(request.Content, complete: false);
        var profile = await GetRequiredProfileAsync(slug, cancellationToken);
        profile.EnsureVersionMatches(request.ExpectedVersion);
        var revision = await GetCurrentDraftAsync(profile, cancellationToken);
        var skills = await ValidateRequirementsAsync(
            request.Content.Requirements,
            cancellationToken
        );
        profile.Save(revision, request.Content, skills);
        audit.Stage(
            "target-profile",
            profile.Id,
            profile.Version,
            "target-profile.draft-saved",
            revision.ToDetail()
        );
        await SaveChangesAsync(cancellationToken);
        return await GetProfileDetailAsync(profile, cancellationToken);
    }

    public async Task<TargetProfileDetail> PublishAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainFrameworkAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var profile = await GetRequiredProfileAsync(slug, cancellationToken);
        profile.EnsureVersionMatches(expectedVersion);
        var revision = await GetCurrentDraftAsync(profile, cancellationToken);
        await ValidateRequirementsAsync(revision.ToDraft().Requirements, cancellationToken);
        profile.Publish(revision);
        audit.Stage(
            "target-profile",
            profile.Id,
            profile.Version,
            "target-profile.published",
            revision.ToDetail()
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetProfileDetailAsync(profile, cancellationToken);
    }

    public async Task<TargetProfileDetail> ReviseAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainFrameworkAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var profile = await GetRequiredProfileAsync(slug, cancellationToken);
        profile.EnsureVersionMatches(expectedVersion);
        var published = await db.ProfileRevisions.SingleOrDefaultAsync(
            x => x.ProfileId == profile.Id && x.Number == profile.PublishedNumber,
            cancellationToken
        ) ?? throw new GrowthConflictException();
        var revision = profile.Revise(published);
        db.ProfileRevisions.Add(revision);
        audit.Stage(
            "target-profile",
            profile.Id,
            profile.Version,
            "target-profile.revision-started",
            revision.ToDetail()
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetProfileDetailAsync(profile, cancellationToken);
    }

    public async Task<PagedResult<GrowthHistorySummary>> HistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewFrameworkAsync(cancellationToken);
        return await audit.SummariesAsync(
            "target-profile",
            (await GetRequiredProfileAsync(slug, cancellationToken)).Id,
            page,
            cancellationToken
        );
    }

    public async Task<GrowthHistoryEntry> HistoryEntryAsync(
        string slug,
        Guid entryId,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewFrameworkAsync(cancellationToken);
        return await audit.EntryAsync(
            "target-profile",
            (await GetRequiredProfileAsync(slug, cancellationToken)).Id,
            entryId,
            cancellationToken
        );
    }

    private async Task<TargetProfile> GetRequiredProfileAsync(
        string slug,
        CancellationToken cancellationToken
    ) =>
        await db.Profiles.SingleOrDefaultAsync(x => x.Slug == slug, cancellationToken)
        ?? throw new GrowthNotFoundException();

    private async Task<TargetProfileRevisionRow> GetCurrentDraftAsync(
        TargetProfile profile,
        CancellationToken cancellationToken
    ) =>
        await db.ProfileRevisions.SingleOrDefaultAsync(
            x => x.ProfileId == profile.Id && x.Number == profile.DraftNumber,
            cancellationToken
        ) ?? throw new GrowthConflictException();

    private async Task<IReadOnlyDictionary<string, Guid>> ValidateRequirementsAsync(
        IReadOnlyList<ProfileRequirement> requirements,
        CancellationToken cancellationToken
    )
    {
        var slugs = requirements.Select(x => x.SkillSlug).ToArray();
        var skills = await db
            .Skills.AsNoTracking()
            .Where(x => slugs.Contains(x.Slug))
            .Select(x => new { x.Slug, x.Id })
            .ToDictionaryAsync(x => x.Slug, x => x.Id, cancellationToken);
        var ids = skills.Values.ToArray();
        var levels = await (
            from revision in db.SkillRevisions.AsNoTracking()
            join level in db.SkillLevels.AsNoTracking()
                on new { revision.SkillId, Revision = revision.Number } equals new
                {
                    level.SkillId,
                    level.Revision,
                }
            where revision.IsPublished && ids.Contains(revision.SkillId)
            select new
            {
                level.SkillId,
                level.Revision,
                level.Key,
            }
        ).ToArrayAsync(cancellationToken);
        if (
            requirements.Any(x =>
                !skills.TryGetValue(x.SkillSlug, out var id)
                || !levels.Any(level =>
                    level.SkillId == id && level.Revision == x.Revision && level.Key == x.LevelKey
                )
            )
        )
            throw new GrowthValidationException("growth.profile.requirements-invalid");
        return skills;
    }

    private async Task<TargetProfileDetail> GetProfileDetailAsync(
        TargetProfile profile,
        CancellationToken cancellationToken
    )
    {
        var revisions = await db
            .ProfileRevisions.AsNoTracking()
            .AsSplitQuery()
            .Where(x =>
                x.ProfileId == profile.Id
                && (x.Number == profile.DraftNumber || x.Number == profile.PublishedNumber)
            )
            .ToArrayAsync(cancellationToken);
        var publishedNumbers = await db
            .ProfileRevisions.AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(x => x.ProfileId == profile.Id && x.IsPublished)
            .OrderByDescending(x => x.Number)
            .Select(x => x.Number)
            .ToArrayAsync(cancellationToken);
        return new(
            profile.Id,
            profile.Slug,
            profile.Version,
            revisions.SingleOrDefault(x => x.Number == profile.DraftNumber)?.ToDetail(),
            revisions.SingleOrDefault(x => x.Number == profile.PublishedNumber)?.ToDetail(),
            publishedNumbers
        );
    }

    private async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new GrowthConflictException();
        }
    }
}
