using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Contracts;
using Umbrine.Growth.Auditing;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;

namespace Umbrine.Growth.Framework;

internal sealed class Skills(
    GrowthDbContext db,
    FrameworkAuthorization authorization,
    GrowthAudit audit,
    TimeProvider clock
) : ISkills
{
    private static readonly string[] DefaultLabels =
    [
        "Basic",
        "Intermediate",
        "Advanced",
        "Expert",
    ];

    public async Task<PagedResult<SkillSummary>> ListAsync(
        PageRequest page,
        string? search,
        string? state,
        Guid[]? tagIds,
        CancellationToken cancellationToken,
        string? sort = null,
        bool descending = false
    )
    {
        await authorization.EnsureCanViewFrameworkAsync(cancellationToken);
        var offset = page.Offset;
        var skills = db.Skills.AsNoTracking().Where(x => x.IsArchived == (state == "archived"));
        if (state == "draft")
            skills = skills.Where(x => x.DraftNumber != null);
        else if (state == "published")
            skills = skills.Where(x => x.PublishedNumber != null);
        else if (!string.IsNullOrEmpty(state) && state != "archived")
            throw new GrowthValidationException("collection.state.invalid");

        if (tagIds is { Length: > 0 })
        {
            if (tagIds.Length > 100)
                throw new GrowthValidationException("growth.tags.invalid");
            var selected = await db
                .Tags.AsNoTracking()
                .Where(x => tagIds.Contains(x.Id))
                .ToArrayAsync(cancellationToken);
            if (selected.Length != tagIds.Distinct().Count())
                throw new GrowthValidationException("growth.tags.invalid");
            foreach (var group in selected.GroupBy(x => x.NormalizedGroup))
            {
                var ids = group.Select(x => x.Id).ToArray();
                skills = skills.Where(x =>
                    db.SkillTags.Any(tag => tag.SkillId == x.Id && ids.Contains(tag.TagId))
                );
            }
        }

        var query =
            from skill in skills
            join revision in db.SkillRevisions.AsNoTracking()
                on new
                {
                    SkillId = skill.Id,
                    Number = skill.DraftNumber ?? skill.PublishedNumber,
                } equals new { revision.SkillId, Number = (int?)revision.Number }
            select new
            {
                skill.Slug,
                skill.Version,
                skill.IsArchived,
                revision.Name,
                HasDraft = skill.DraftNumber != null,
                PublishedRevision = skill.PublishedNumber,
            };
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
            .Select(x => new SkillSummary(
                x.Slug,
                x.Name,
                x.HasDraft,
                x.PublishedRevision,
                x.Version,
                x.IsArchived
            ))
            .ToArrayAsync(cancellationToken);
        return new(rows, page.PageIndex, page.PageSize, total);
    }

    public async Task<SkillDetail> CreateAsync(CancellationToken cancellationToken)
    {
        await authorization.EnsureCanMaintainFrameworkAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var skill = Skill.Create(db.RequiredOrganization, clock.GetUtcNow());
        var content = new SkillDraft(
            "",
            "",
            DefaultLabels
                .Select(label => new SkillLevelDraft(label.ToLowerInvariant(), label, "", []))
                .ToArray()
        );
        var revision = SkillRevisionRow.Create(skill, 1, content, sourceText: "");
        db.Skills.Add(skill);
        db.SkillRevisions.Add(revision);
        audit.Stage("skill", skill.Id, skill.Version, "skill.created", revision.ToDetail());
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetSkillDetailAsync(skill, cancellationToken);
    }

    public async Task<SkillDetail> GetAsync(string slug, CancellationToken cancellationToken)
    {
        await authorization.EnsureCanViewFrameworkAsync(cancellationToken);
        return await GetSkillDetailAsync(
            await db
                .Skills.AsNoTracking()
                .SingleOrDefaultAsync(x => x.Slug == slug, cancellationToken)
                ?? throw new GrowthNotFoundException(),
            cancellationToken
        );
    }

    public async Task<SkillRevision> GetRevisionAsync(
        string slug,
        int number,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewFrameworkAsync(cancellationToken);
        var skill = await GetRequiredSkillAsync(slug, cancellationToken);
        var revision = await db
            .SkillRevisions.AsNoTracking()
            .AsSplitQuery()
            .SingleOrDefaultAsync(
                x => x.SkillId == skill.Id && x.Number == number,
                cancellationToken
            )
            ?? throw new GrowthNotFoundException();
        return revision.ToDetail();
    }

    public async Task<SkillDetail> SaveDraftAsync(
        string slug,
        SaveSkillDraft request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var result = await SaveDraftCoreAsync(slug, request, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    /// <summary>Saves and flushes an authorized skill draft in the caller's transaction, without publishing or committing.</summary>
    internal Task<SkillDetail> SaveDraftCoreAsync(
        string slug,
        SaveSkillDraft request,
        CancellationToken cancellationToken
    ) =>
        ChangeDraftCoreAsync(
            slug,
            request.ExpectedVersion,
            (skill, revision) => skill.Save(revision, request.Content),
            "skill.draft-saved",
            cancellationToken
        );

    public Task<SkillDetail> PublishAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    ) =>
        ChangeDraftAsync(
            slug,
            expectedVersion,
            (skill, revision) => skill.Publish(revision),
            "skill.published",
            cancellationToken
        );

    public async Task<SkillDetail> ReviseAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainFrameworkAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var skill = await GetRequiredSkillAsync(slug, cancellationToken);
        skill.EnsureVersionMatches(expectedVersion);
        var published = await db.SkillRevisions.SingleOrDefaultAsync(
            x => x.SkillId == skill.Id && x.Number == skill.PublishedNumber,
            cancellationToken
        ) ?? throw new GrowthConflictException();
        var revision = skill.Revise(published);
        db.SkillRevisions.Add(revision);
        audit.Stage(
            "skill",
            skill.Id,
            skill.Version,
            "skill.revision-started",
            revision.ToDetail()
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetSkillDetailAsync(skill, cancellationToken);
    }

    public async Task<SkillDetail> SetTagsAsync(
        string slug,
        SetSkillTags request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var result = await SetTagsCoreAsync(slug, request, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    /// <summary>Validates, records and flushes a classification change in the caller's transaction.</summary>
    internal async Task<SkillDetail> SetTagsCoreAsync(
        string slug,
        SetSkillTags request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainFrameworkAsync(cancellationToken);
        if (request.TagIds.Count > 100 || request.TagIds.Distinct().Count() != request.TagIds.Count)
            throw new GrowthValidationException("growth.tags.invalid");

        var skill = await GetRequiredSkillAsync(slug, cancellationToken);
        skill.EnsureVersionMatches(request.ExpectedVersion);
        skill.RequireActive();
        var requested = request.TagIds.ToArray();
        var selectedTags = await db
            .Tags.AsNoTracking()
            .Where(x => requested.Contains(x.Id))
            .ToArrayAsync(cancellationToken);
        if (selectedTags.Length != requested.Length)
            throw new GrowthValidationException("growth.tags.invalid");
        var existing = await db
            .SkillTags.Where(x => x.SkillId == skill.Id)
            .ToArrayAsync(cancellationToken);
        if (existing.Select(x => x.TagId).ToHashSet().SetEquals(requested))
            return await GetSkillDetailAsync(skill, cancellationToken);
        db.SkillTags.RemoveRange(existing.Where(x => !requested.Contains(x.TagId)));
        db.SkillTags.AddRange(
            requested
                .Where(id => existing.All(x => x.TagId != id))
                .Select(id => new SkillTagAssignment
                {
                    OrganizationId = skill.OrganizationId,
                    SkillId = skill.Id,
                    TagId = id,
                })
        );
        skill.RecordClassificationChange();
        audit.Stage(
            "skill",
            skill.Id,
            skill.Version,
            "skill.tags-changed",
            new { Tags = selectedTags.Select(x => x.ToDetail()).ToArray() }
        );
        await SaveChangesAsync(cancellationToken);
        return await GetSkillDetailAsync(skill, cancellationToken);
    }

    public Task<SkillDetail> ArchiveAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    ) =>
        ChangeAvailabilityAsync(
            slug,
            expectedVersion,
            skill => skill.Archive(expectedVersion),
            "skill.archived",
            cancellationToken
        );

    public Task<SkillDetail> RestoreAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    ) =>
        ChangeAvailabilityAsync(
            slug,
            expectedVersion,
            skill => skill.Restore(expectedVersion),
            "skill.restored",
            cancellationToken
        );

    private async Task<SkillDetail> ChangeAvailabilityAsync(
        string slug,
        long expectedVersion,
        Action<Skill> change,
        string action,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainFrameworkAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var skill = await GetRequiredSkillAsync(slug, cancellationToken);
        skill.EnsureVersionMatches(expectedVersion);
        change(skill);
        var snapshot = await GetSkillDetailAsync(skill, cancellationToken);
        audit.Stage("skill", skill.Id, skill.Version, action, snapshot);
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return snapshot;
    }

    public async Task DeleteAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainFrameworkAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var skill = await GetRequiredSkillAsync(slug, cancellationToken);
        skill.EnsureVersionMatches(expectedVersion);
        if (skill.PublishedNumber is not null)
            throw new GrowthConflictException();
        var snapshot = await GetSkillDetailAsync(skill, cancellationToken);
        var revisions = await db
            .SkillRevisions.Where(x => x.SkillId == skill.Id)
            .ToArrayAsync(cancellationToken);
        if (revisions.Any(x => x.IsPublished))
            throw new GrowthConflictException();
        db.SkillTags.RemoveRange(
            await db.SkillTags.Where(x => x.SkillId == skill.Id).ToArrayAsync(cancellationToken)
        );
        db.SkillRevisions.RemoveRange(revisions);
        db.Skills.Remove(skill);
        audit.Stage("skill", skill.Id, skill.Version + 1, "skill.deleted", snapshot);
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<PagedResult<GrowthHistorySummary>> HistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewFrameworkAsync(cancellationToken);
        var skill = await GetRequiredSkillAsync(slug, cancellationToken);
        return await audit.SummariesAsync("skill", skill.Id, page, cancellationToken);
    }

    public async Task<GrowthHistoryEntry> HistoryEntryAsync(
        string slug,
        Guid entryId,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewFrameworkAsync(cancellationToken);
        var skill = await GetRequiredSkillAsync(slug, cancellationToken);
        return await audit.EntryAsync("skill", skill.Id, entryId, cancellationToken);
    }

    private async Task<Skill> GetRequiredSkillAsync(
        string slug,
        CancellationToken cancellationToken
    ) =>
        await db.Skills.SingleOrDefaultAsync(x => x.Slug == slug, cancellationToken)
        ?? throw new GrowthNotFoundException();

    private async Task<SkillDetail> ChangeDraftAsync(
        string slug,
        long expectedVersion,
        Action<Skill, SkillRevisionRow> change,
        string action,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var result = await ChangeDraftCoreAsync(
            slug,
            expectedVersion,
            change,
            action,
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private async Task<SkillDetail> ChangeDraftCoreAsync(
        string slug,
        long expectedVersion,
        Action<Skill, SkillRevisionRow> change,
        string action,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainFrameworkAsync(cancellationToken);
        var skill = await GetRequiredSkillAsync(slug, cancellationToken);
        skill.EnsureVersionMatches(expectedVersion);
        var revision = await db.SkillRevisions.SingleOrDefaultAsync(
            x => x.SkillId == skill.Id && x.Number == skill.DraftNumber,
            cancellationToken
        ) ?? throw new GrowthConflictException();
        change(skill, revision);
        audit.Stage("skill", skill.Id, skill.Version, action, revision.ToDetail());
        await SaveChangesAsync(cancellationToken);
        return await GetSkillDetailAsync(skill, cancellationToken);
    }

    private async Task<SkillDetail> GetSkillDetailAsync(
        Skill skill,
        CancellationToken cancellationToken
    )
    {
        var revisions = await db
            .SkillRevisions.AsNoTracking()
            .AsSplitQuery()
            .Where(x =>
                x.SkillId == skill.Id
                && (x.Number == skill.DraftNumber || x.Number == skill.PublishedNumber)
            )
            .ToArrayAsync(cancellationToken);
        var publishedNumbers = await db
            .SkillRevisions.AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(x => x.SkillId == skill.Id && x.IsPublished)
            .OrderByDescending(x => x.Number)
            .Select(x => x.Number)
            .ToArrayAsync(cancellationToken);
        var tags = await db
            .SkillTags.AsNoTracking()
            .Where(x => x.SkillId == skill.Id)
            .OrderBy(x => x.TagId)
            .Select(x => x.TagId)
            .ToArrayAsync(cancellationToken);
        return new(
            skill.Id,
            skill.Slug,
            skill.Version,
            revisions.SingleOrDefault(x => x.Number == skill.DraftNumber)?.ToDetail(),
            revisions.SingleOrDefault(x => x.Number == skill.PublishedNumber)?.ToDetail(),
            publishedNumbers,
            tags,
            skill.IsArchived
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
        catch (DbUpdateException exception)
            when (exception.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation }
            )
        {
            throw new GrowthConflictException();
        }
    }
}
