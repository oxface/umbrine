using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Growth.Auditing;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Mentoring;
using Umbrine.Growth.Persistence;
using Umbrine.Growth.Roadmaps;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Growth.Experience;

internal sealed class PracticalExperience(
    GrowthDbContext db,
    RoadmapAuthorization authorization,
    MentoringAccess mentoring,
    GrowthAudit audit,
    TimeProvider clock
) : IPracticalExperience
{
    private async Task<PersonnelDirectoryEntry> ReaderAsync(
        string? slug,
        CancellationToken cancellationToken
    )
    {
        if (slug is null)
            return await authorization.RequireSelfAsync(cancellationToken);
        var reader = await mentoring.RequireReaderAsync(cancellationToken);
        var person = await mentoring.FindPersonAsync(slug, cancellationToken);
        if (
            !await (await mentoring.ReaderAssignmentsAsync(reader, cancellationToken)).AnyAsync(
                x => x.PersonId == person.Id,
                cancellationToken
            )
        )
            throw new GrowthNotFoundException();
        return person;
    }

    /// <summary>Loads the current version of each complete, active entry that estimates at least one of
    /// <paramref name="skillSlugs" />, with its full content and evidence.</summary>
    /// <remarks>The skill scope is applied in SQL, so entries outside it are never read, nor is their evidence.
    /// Matching entries keep all of their skill estimates.</remarks>
    internal async Task<ExperienceSnapshot[]> SourcesAsync(
        string? personSlug,
        string[] skillSlugs,
        CancellationToken cancellationToken
    )
    {
        var person = await ReaderAsync(personSlug, cancellationToken);
        return (
            await db
                .ExperienceEntries.AsNoTracking()
                .Where(x =>
                    x.PersonId == person.Id
                    && !x.IsArchived
                    && x.IsComplete
                    && x.Skills.Any(skill => skillSlugs.Contains(skill.SkillSlug))
                )
                .ToArrayAsync(cancellationToken)
        )
            .Select(x => x.Snapshot())
            .ToArray();
    }

    /// <summary>Lists the current version of each complete, active entry per estimated skill in
    /// <paramref name="skillSlugs" />, without loading entry text or evidence.</summary>
    /// <remarks>Applies the same reader admission, completeness filter and skill scope as
    /// <see cref="SourcesAsync" />.</remarks>
    internal async Task<ExperienceSourceKey[]> SourceKeysAsync(
        string? personSlug,
        string[] skillSlugs,
        CancellationToken cancellationToken
    )
    {
        var person = await ReaderAsync(personSlug, cancellationToken);
        return await db
            .ExperienceEntries.AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(x => x.PersonId == person.Id && !x.IsArchived && x.IsComplete)
            .SelectMany(
                x => x.Skills.Where(skill => skillSlugs.Contains(skill.SkillSlug)),
                (entry, skill) => new ExperienceSourceKey(entry.Id, entry.Version, skill.SkillSlug)
            )
            .ToArrayAsync(cancellationToken);
    }

    /// <summary>Reads a person's latest confirmation per skill, newest first.</summary>
    /// <remarks>The latest row per skill (by confirmation time, then review ID) is selected in SQL, so
    /// superseded confirmations and their source snapshots are never read.</remarks>
    /// <param name="skillSlugs">Restricts the read to these skills; <see langword="null" /> reads every
    /// confirmed skill.</param>
    internal static async Task<ConfirmedExperience[]> ConfirmedAsync(
        GrowthDbContext db,
        Guid personId,
        string[]? skillSlugs,
        CancellationToken cancellationToken
    )
    {
        var rows = db.ConfirmedExperience.AsNoTracking().Where(x => x.PersonId == personId);
        if (skillSlugs is not null)
            rows = rows.Where(x => skillSlugs.Contains(x.SkillSlug));

        // A person's review confirms a skill at most once, so the review ID identifies the latest row.
        var latest = await rows.Where(x =>
                x.ReviewId
                == rows.Where(y => y.SkillSlug == x.SkillSlug)
                    .OrderByDescending(y => y.ConfirmedAt)
                    .ThenByDescending(y => y.ReviewId)
                    .Select(y => y.ReviewId)
                    .First()
            )
            .OrderByDescending(x => x.ConfirmedAt)
            .ThenByDescending(x => x.ReviewId)
            .Select(x => x.Content)
            .ToArrayAsync(cancellationToken);

        return latest.Select(x => x.Deserialize<ConfirmedExperience>()!).ToArray();
    }

    public async Task<ExperienceWorkspace> WorkspaceAsync(
        string? personSlug,
        CancellationToken cancellationToken
    )
    {
        var person = await ReaderAsync(personSlug, cancellationToken);
        var policy = await ExperiencePolicies.CurrentAsync(db, cancellationToken);
        // Totals need only dates and skill estimates; entry text and evidence are never loaded.
        var estimates = await db
            .ExperienceEntries.AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(x => x.PersonId == person.Id && !x.IsArchived && x.IsComplete)
            .SelectMany(
                x => x.Skills,
                (entry, skill) =>
                    new
                    {
                        entry.Id,
                        entry.StartsOn,
                        entry.EndsOn,
                        skill.SkillSlug,
                        skill.SkillName,
                        skill.ActiveMonths,
                    }
            )
            .ToArrayAsync(cancellationToken);
        var claimed = estimates
            .GroupBy(x => x.SkillSlug)
            .Select(skill =>
            {
                // Names are captured per entry; the most recent period's name represents the skill.
                var name = skill
                    .OrderByDescending(x => x.EndsOn)
                    .ThenByDescending(x => x.Id)
                    .First()
                    .SkillName;
                var periods = skill
                    .Select(x => new ExperiencePeriod(x.StartsOn, x.EndsOn, x.ActiveMonths))
                    .ToArray();
                return ExperienceMath.Result(
                    skill.Key,
                    name,
                    ExperienceMath.Total(periods),
                    policy
                );
            })
            .OrderBy(x => x.SkillName)
            .ToArray();
        return new(
            person.Slug,
            person.DisplayName,
            policy,
            claimed,
            await ConfirmedAsync(db, person.Id, null, cancellationToken)
        );
    }

    public async Task<PagedResult<ExperienceDetail>> ListAsync(
        string? personSlug,
        PageRequest page,
        string? search,
        bool archived,
        CancellationToken cancellationToken
    )
    {
        var person = await ReaderAsync(personSlug, cancellationToken);
        var query = db
            .ExperienceEntries.AsNoTracking()
            .Where(x => x.PersonId == person.Id && x.IsArchived == archived);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern =
                "%"
                + search
                    .Trim()
                    .Replace("\\", "\\\\", StringComparison.Ordinal)
                    .Replace("%", "\\%", StringComparison.Ordinal)
                    .Replace("_", "\\_", StringComparison.Ordinal)
                + "%";
            query = query.Where(x => EF.Functions.ILike(x.Title, pattern, "\\"));
        }

        var count = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderBy(x => x.Title)
            .ThenBy(x => x.Id)
            .Skip(page.Offset)
            .Take(page.PageSize)
            .ToArrayAsync(cancellationToken);
        return new(rows.Select(x => x.Detail()).ToArray(), page.PageIndex, page.PageSize, count);
    }

    public async Task<ExperienceDetail> GetAsync(
        Guid id,
        string? personSlug,
        CancellationToken cancellationToken
    )
    {
        var person = await ReaderAsync(personSlug, cancellationToken);
        return (
            await db
                .ExperienceEntries.AsNoTracking()
                .SingleOrDefaultAsync(x => x.PersonId == person.Id && x.Id == id, cancellationToken)
        )?.Detail() ?? throw new GrowthNotFoundException();
    }

    public async Task<ExperienceDetail> CreateAsync(CancellationToken cancellationToken)
    {
        var person = await authorization.RequireSelfAsync(cancellationToken);
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var row = new ExperienceRow
        {
            OrganizationId = db.RequiredOrganization,
            PersonId = person.Id,
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            Title = "Untitled experience",
            StartsOn = today,
            EndsOn = today,
        };
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.ExperienceEntries.Add(row);
        audit.Stage(
            "practical-experience",
            row.Id,
            row.Version,
            "experience.created",
            row.Detail()
        );
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return row.Detail();
    }

    public async Task<ExperienceDetail> SaveAsync(
        Guid id,
        SaveExperience request,
        CancellationToken cancellationToken
    )
    {
        var person = await authorization.RequireSelfAsync(cancellationToken);
        Validate(request.Content);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await db.ExperienceEntries.SingleOrDefaultAsync(
            x => x.PersonId == person.Id && x.Id == id,
            cancellationToken
        ) ?? throw new GrowthNotFoundException();
        if (row.Version != request.ExpectedVersion || row.IsArchived)
            throw new GrowthConflictException();
        var skills = new List<ExperienceSkill>();
        var skillIds = new Dictionary<string, Guid>();
        foreach (var item in request.Content.Skills)
        {
            var definition = await (
                from skill in db.Skills.AsNoTracking()
                join revision in db.SkillRevisions.AsNoTracking().IgnoreAutoIncludes()
                    on new { SkillId = skill.Id, Number = skill.PublishedNumber } equals new
                    {
                        revision.SkillId,
                        Number = (int?)revision.Number,
                    }
                where skill.Slug == item.SkillSlug && !skill.IsArchived
                select new { skill.Id, revision.Name }
            ).SingleOrDefaultAsync(cancellationToken);
            // Retained archived references stay editable; new archived references cannot be introduced.
            var retained = row.Skills.SingleOrDefault(x => x.SkillSlug == item.SkillSlug);
            var name = definition?.Name ?? retained?.SkillName;
            if (name is null)
                throw new GrowthValidationException("growth.roadmap.reference-invalid");
            skills.Add(item with { SkillName = name });
            skillIds.Add(item.SkillSlug, definition?.Id ?? retained!.SkillId);
        }

        row.Edit(request.Content with { Skills = skills }, skillIds);
        row.Version++;
        audit.Stage("practical-experience", row.Id, row.Version, "experience.saved", row.Detail());
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return row.Detail();
    }

    public async Task<ExperienceDetail> ArchiveAsync(
        Guid id,
        GrowthVersion request,
        CancellationToken cancellationToken
    )
    {
        var person = await authorization.RequireSelfAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await db.ExperienceEntries.SingleOrDefaultAsync(
            x => x.PersonId == person.Id && x.Id == id,
            cancellationToken
        ) ?? throw new GrowthNotFoundException();
        if (row.Version != request.ExpectedVersion || row.IsArchived)
            throw new GrowthConflictException();
        row.IsArchived = true;
        row.Version++;
        audit.Stage(
            "practical-experience",
            row.Id,
            row.Version,
            "experience.archived",
            row.Detail()
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return row.Detail();
    }

    public async Task<PagedResult<GrowthHistorySummary>> HistoryAsync(
        Guid id,
        string? personSlug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await RequireHistorySubjectAsync(id, personSlug, cancellationToken);
        return await audit.SummariesAsync("practical-experience", id, page, cancellationToken);
    }

    public async Task<GrowthHistoryEntry> HistoryEntryAsync(
        Guid id,
        string? personSlug,
        Guid entryId,
        CancellationToken cancellationToken
    )
    {
        await RequireHistorySubjectAsync(id, personSlug, cancellationToken);
        return await audit.EntryAsync("practical-experience", id, entryId, cancellationToken);
    }

    /// <summary>Applies the same read admission as <see cref="GetAsync"/> without loading the record's evidence.</summary>
    private async Task RequireHistorySubjectAsync(
        Guid id,
        string? personSlug,
        CancellationToken cancellationToken
    )
    {
        var person = await ReaderAsync(personSlug, cancellationToken);
        if (
            !await db
                .ExperienceEntries.AsNoTracking()
                .IgnoreAutoIncludes()
                .AnyAsync(x => x.PersonId == person.Id && x.Id == id, cancellationToken)
        )
            throw new GrowthNotFoundException();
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

    private void Validate(ExperienceDraft value)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        if (
            string.IsNullOrWhiteSpace(value.Title)
            || value.Title.Length > 300
            || value.Context is null
            || value.Context.Length > 8000
            || value.Frequency is null
            || value.Frequency.Length > 4000
            || value.Responsibilities is null
            || value.Responsibilities.Length > 8000
            || value.StartsOn > value.EndsOn
            || value.EndsOn > today
            || value.Skills is null
            || value.Evidence is null
            || value.Skills.Any(x => x is null)
            || value.Evidence.Any(x => x is null)
            || value.Skills.Count > 100
            || value.Skills.Select(x => x.SkillSlug).Distinct().Count() != value.Skills.Count
            || value.Evidence.Count > 100
        )
            throw new GrowthValidationException("growth.experience.invalid");
        var maximum = ExperienceMath.CalendarMonths(value.StartsOn, value.EndsOn);
        if (
            value.Skills.Any(x =>
                string.IsNullOrWhiteSpace(x.SkillSlug)
                || x.ActiveMonths <= 0
                || x.ActiveMonths > decimal.Round(maximum, 4)
                || decimal.Round(x.ActiveMonths, 4) != x.ActiveMonths
            )
            || value.Evidence.Any(x =>
                x.Label is null
                || x.SuppliedText is null
                || x.Label.Length > 300
                || x.SuppliedText.Length > 16000
                || x.Url?.Length > 4000
                || (
                    !string.IsNullOrWhiteSpace(x.Url)
                    && (
                        !Uri.TryCreate(x.Url, UriKind.Absolute, out var uri)
                        || uri.Scheme is not ("https" or "http")
                    )
                )
            )
        )
            throw new GrowthValidationException("growth.experience.invalid");
    }
}
