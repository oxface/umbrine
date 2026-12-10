using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviewers;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Openings;
using Umbrine.Hiring.Persistence;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Hiring.Interviewers;

internal sealed partial class InterviewersService(
    HiringDbContext db,
    OpeningAuthorization openingAuthorization,
    InterviewerAuthorization authorization,
    CriterionAuthorization criterionAuthorization,
    OpeningSources sources,
    IPersonnelDirectory people,
    IActorContextAccessor actors,
    TimeProvider clock
) : IInterviewersService
{
    public async Task<PagedResult<InterviewerExpertiseDetail>> ListAsync(
        PageRequest page,
        string? search,
        string? state,
        bool descending,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewAsync(cancellationToken);
        await criterionAuthorization.EnsureCanViewCriteriaAsync(cancellationToken);
        var profiles = await GetRegistryDetailsAsync(cancellationToken);
        var filtered = profiles.Where(x =>
            MatchesSearch(x, search)
            && (state != "accepting" || x.IsAvailable && x.IsAcceptingInterviews)
            && (state != "paused" || !x.IsAcceptingInterviews)
            && (state != "unavailable" || !x.IsAvailable)
        );
        var sorted = descending
            ? filtered.OrderByDescending(x => x.DisplayName, StringComparer.OrdinalIgnoreCase)
            : filtered.OrderBy(x => x.DisplayName, StringComparer.OrdinalIgnoreCase);
        return CreatePage(sorted.ThenBy(x => x.PersonId), page);
    }

    public async Task<
        PagedResult<InterviewerRegistrationCandidate>
    > ListRegistrationCandidatesAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainAsync(cancellationToken);
        var registered = await InterviewerQueries
            .Registry(db)
            .Select(x => x.PersonId)
            .ToArrayAsync(cancellationToken);
        var candidates = (await people.ListAsync(cancellationToken))
            .Where(x =>
                x.IsAvailable
                && !registered.Contains(x.Id)
                && (
                    string.IsNullOrWhiteSpace(search)
                    || x.DisplayName.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase)
                )
            )
            .Select(x => new InterviewerRegistrationCandidate(x.Id, x.Slug, x.DisplayName));
        return CreatePage(candidates, page);
    }

    public async Task<InterviewerExpertiseDetail> RegisterAsync(
        RegisterInterviewer request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainAsync(cancellationToken);
        await criterionAuthorization.EnsureCanViewCriteriaAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var detail = (await RegisterPeopleAsync([request.PersonId], cancellationToken)).Single();
        await transaction.CommitAsync(cancellationToken);
        return detail;
    }

    // Registers available, unregistered people with their audit entries and flushes them inside
    // the caller's transaction. Existing profiles are returned unchanged and get no new entry.
    private async Task<IReadOnlyList<InterviewerExpertiseDetail>> RegisterPeopleAsync(
        IReadOnlyList<Guid> personIds,
        CancellationToken cancellationToken
    )
    {
        var available = (await people.ListByIdAsync(personIds, cancellationToken))
            .Where(x => x.IsAvailable)
            .ToDictionary(x => x.Id);
        if (personIds.Any(id => !available.ContainsKey(id)))
            throw new HiringValidationException("hiring.interviewer.member-unavailable");

        var ids = personIds.ToArray();
        var existing = await db
            .InterviewerExpertise.AsSplitQuery()
            .Where(profile => ids.Contains(profile.PersonId))
            .ToArrayAsync(cancellationToken);
        var registered = ids.Except(existing.Select(profile => profile.PersonId))
            .Select(id =>
                InterviewerExpertise.Register(db.RequiredOrganization, id, available[id].Slug)
            )
            .ToArray();
        db.InterviewerExpertise.AddRange(registered);
        var details = (
            await GetProfileDetailsAsync([.. existing, .. registered], cancellationToken)
        ).ToDictionary(x => x.PersonId);
        foreach (var profile in registered)
            StageHistory(
                "interviewer",
                profile.PersonId,
                "interviewer.registered",
                new { Expertise = details[profile.PersonId] }
            );

        await SaveChangesAsync(cancellationToken);
        return ids.Select(id => details[id]).ToArray();
    }

    public async Task<InterviewerExpertiseDetail> GetExpertiseAsync(
        string personSlug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewAsync(cancellationToken);
        await criterionAuthorization.EnsureCanViewCriteriaAsync(cancellationToken);
        return (
            await GetProfileDetailsAsync(
                [await GetRequiredProfileAsync(personSlug, cancellationToken)],
                cancellationToken
            )
        ).Single();
    }

    public async Task<InterviewerExpertiseDetail> SaveExpertiseAsync(
        string personSlug,
        SaveInterviewerExpertise request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainAsync(cancellationToken);
        await criterionAuthorization.EnsureCanViewCriteriaAsync(cancellationToken);
        InterviewerExpertise.Validate(request);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var profile = await GetRequiredProfileAsync(personSlug, cancellationToken);
        var available = (await people.ListAsync(cancellationToken)).Any(x =>
            x.Id == profile.PersonId && x.IsAvailable
        );
        if (!available)
            throw new HiringValidationException("hiring.interviewer.member-unavailable");
        foreach (
            var qualification in request.Qualifications.Where(qualification =>
                !profile.ContainsQualification(qualification)
            )
        )
        {
            var source = await GetQualificationSourceAsync(
                qualification.CriterionSlug,
                qualification.Revision,
                cancellationToken
            );
            if (
                source.RubricFingerprint != qualification.RubricFingerprint
                || !source.Revision.Content.Levels.Any(x => x.Key == qualification.MaximumLevelKey)
            )
                throw new HiringConflictException();
        }

        profile.UpdateExpertise(request);
        var detail = (await GetProfileDetailsAsync([profile], cancellationToken)).Single();
        StageHistory(
            "interviewer",
            profile.PersonId,
            "interviewer.expertise-saved",
            new { Expertise = detail }
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return detail;
    }

    public async Task<InterviewerQualificationSource> GetQualificationSourceAsync(
        string criterionSlug,
        int revision,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewAsync(cancellationToken);
        await criterionAuthorization.EnsureCanViewCriteriaAsync(cancellationToken);
        string[] criterionSlugs = [criterionSlug];
        var row = await InterviewerQueries
            .Rubrics(db, criterionSlugs)
            .Where(x => x.Revision.Number == revision)
            .Select(x => x.Revision)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new HiringValidationException("hiring.interviewer.criterion-unavailable");
        return new(criterionSlug, row.ToDetail(), InterviewerCoverage.Fingerprint(row.ToDraft()));
    }

    private async Task<InterviewerExpertise> GetRequiredProfileAsync(
        string slug,
        CancellationToken cancellationToken
    ) =>
        await db.InterviewerExpertise.SingleOrDefaultAsync(
            x => x.PersonSlug == slug,
            cancellationToken
        ) ?? throw new HiringValidationException("hiring.interviewer.member-unavailable");

    private async Task<IReadOnlyList<InterviewerExpertiseDetail>> GetRegistryDetailsAsync(
        CancellationToken cancellationToken
    ) =>
        await GetProfileDetailsAsync(
            await InterviewerQueries.Registry(db).ToArrayAsync(cancellationToken),
            cancellationToken
        );

    private async Task<IReadOnlyList<InterviewerExpertiseDetail>> GetProfileDetailsAsync(
        IReadOnlyList<InterviewerExpertise> profiles,
        CancellationToken cancellationToken
    )
    {
        var directory = (await people.ListAsync(cancellationToken)).ToDictionary(x => x.Id);
        var slugs = profiles
            .SelectMany(x => x.Qualifications)
            .Select(x => x.CriterionSlug)
            .Distinct()
            .ToArray();
        var revisions = await InterviewerQueries.Rubrics(db, slugs).ToArrayAsync(cancellationToken);
        var lookup = revisions.ToDictionary(x => (x.Slug, x.Revision.Number), x => x.Revision);
        return profiles
            .Select(profile =>
            {
                var person = directory.GetValueOrDefault(profile.PersonId);
                var criteria = profile
                    .ToQualifications()
                    .Select(qualification =>
                    {
                        var revision = lookup.GetValueOrDefault(
                            (qualification.CriterionSlug, qualification.Revision)
                        );
                        var level = revision
                            ?.ToDraft()
                            .Levels.SingleOrDefault(x => x.Key == qualification.MaximumLevelKey);
                        return new InterviewerCriterionExpertise(
                            qualification,
                            revision?.Name ?? qualification.CriterionSlug,
                            level?.Label ?? qualification.MaximumLevelKey,
                            revision is null
                                || level is null
                                || InterviewerCoverage.Fingerprint(revision.ToDraft())
                                    != qualification.RubricFingerprint
                        );
                    })
                    .ToArray();
                return new InterviewerExpertiseDetail(
                    profile.PersonId,
                    profile.PersonSlug,
                    person?.DisplayName ?? profile.PersonSlug,
                    person?.IsAvailable ?? false,
                    profile.Version,
                    profile.IsAcceptingInterviews,
                    criteria,
                    profile.Technologies.ToArray(),
                    profile.Notes
                );
            })
            .ToArray();
    }

    private static bool MatchesSearch(InterviewerExpertiseDetail profile, string? search) =>
        string.IsNullOrWhiteSpace(search)
        || string.Join(
                ' ',
                new[] { profile.DisplayName, profile.Notes }
                    .Concat(profile.Technologies)
                    .Concat(
                        profile.Criteria.Select(x =>
                            x.Name + " " + x.Qualification.TechnologyContext
                        )
                    )
            )
            .Contains(search.Trim(), StringComparison.OrdinalIgnoreCase);

    private static PagedResult<T> CreatePage<T>(IEnumerable<T> items, PageRequest page)
    {
        var offset = page.Offset;
        var rows = items.ToArray();
        return new(
            rows.Skip(offset).Take(page.PageSize).ToArray(),
            page.PageIndex,
            page.PageSize,
            rows.Length
        );
    }

    private void StageHistory(string subjectType, Guid subjectId, string action, object payload)
    {
        var now = clock.GetUtcNow();
        new EfAudit<HiringDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                actors.Current,
                "hiring",
                action,
                subjectType,
                subjectId.ToString("D"),
                "accepted",
                1,
                JsonSerializer.SerializeToElement(payload),
                tenantKey: db.RequiredOrganizationKey
            )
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
            throw new HiringConflictException();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            )
        {
            throw new HiringConflictException();
        }
    }
}
