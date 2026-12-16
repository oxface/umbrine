using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviewers;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Openings;

namespace Umbrine.Hiring.Interviewers;

internal sealed partial class InterviewersService
{
    public async Task<OpeningInterviewerPoolDetail> GetPoolAsync(
        string openingSlug,
        CancellationToken cancellationToken
    )
    {
        await openingAuthorization.EnsureCanViewOpeningsAsync(cancellationToken);
        await authorization.EnsureCanViewAsync(cancellationToken);
        await criterionAuthorization.EnsureCanViewCriteriaAsync(cancellationToken);
        var opening = await GetRequiredOpeningAsync(openingSlug, cancellationToken);
        var pool = await db
            .OpeningInterviewerPools.AsNoTracking()
            .SingleOrDefaultAsync(x => x.OpeningId == opening.Id, cancellationToken);
        return await GetPoolDetailAsync(opening, pool, cancellationToken);
    }

    public async Task<PagedResult<InterviewerCandidate>> ListCandidatesAsync(
        string openingSlug,
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    )
    {
        await openingAuthorization.EnsureCanMaintainOpeningsAsync(cancellationToken);
        var current = await GetPoolAsync(openingSlug, cancellationToken);
        var opening = await GetRequiredOpeningAsync(openingSlug, cancellationToken);
        var source = await sources.ResolveAsync(opening.ToDraft(), cancellationToken);
        var alreadyCovered = current
            .Coverage.Where(x => x.InterviewerIds.Count > 0)
            .Select(x => x.CriterionSlug)
            .ToHashSet();
        var candidates = (await GetRegistryDetailsAsync(cancellationToken))
            .Where(x =>
                x.IsAvailable
                && x.IsAcceptingInterviews
                && MatchesSearch(x, search)
                && current.Members.All(m => m.PersonId != x.PersonId)
            )
            .Select(profile =>
            {
                var coverage = InterviewerCoverage.Resolve(
                    opening.ToDraft(),
                    source,
                    [ToMember(profile)]
                );
                return new InterviewerCandidate(
                    profile.PersonId,
                    profile.PersonSlug,
                    profile.DisplayName,
                    coverage.Count(x => x.InterviewerIds.Count > 0),
                    coverage.Count(x =>
                        x.InterviewerIds.Count > 0 && !alreadyCovered.Contains(x.CriterionSlug)
                    ),
                    coverage.Count,
                    coverage.Count(x => x.ReviewRequiredIds.Count > 0),
                    profile.Technologies
                );
            })
            .OrderByDescending(x => x.AdditionalCriteria)
            .ThenByDescending(x => x.CoveredCriteria)
            .ThenBy(x => x.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.PersonId);
        return CreatePage(candidates, page);
    }

    public async Task<OpeningInterviewerPoolDetail> SavePoolAsync(
        string openingSlug,
        SaveOpeningInterviewerPool request,
        CancellationToken cancellationToken
    )
    {
        await openingAuthorization.EnsureCanMaintainOpeningsAsync(cancellationToken);
        await authorization.EnsureCanViewAsync(cancellationToken);
        await criterionAuthorization.EnsureCanViewCriteriaAsync(cancellationToken);
        OpeningInterviewerPool.Validate(request);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var opening = await GetRequiredOpeningAsync(openingSlug, cancellationToken);
        var pool = await db.OpeningInterviewerPools.SingleOrDefaultAsync(
            x => x.OpeningId == opening.Id,
            cancellationToken
        );
        if ((pool?.Version ?? 0) != request.ExpectedVersion)
            throw new HiringConflictException();
        var detail = await ReplacePoolMembersAsync(opening, pool, request, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return detail;
    }

    // Checks eligibility of newly selected people, replaces the members and flushes the change with
    // its audit entry inside the caller's transaction; the caller has checked the pool version.
    private async Task<OpeningInterviewerPoolDetail> ReplacePoolMembersAsync(
        Opening opening,
        OpeningInterviewerPool? pool,
        SaveOpeningInterviewerPool request,
        CancellationToken cancellationToken
    )
    {
        var eligible = (await GetRegistryDetailsAsync(cancellationToken))
            .Where(x => x.IsAvailable && x.IsAcceptingInterviews)
            .Select(x => x.PersonId)
            .ToHashSet();
        if (request.PersonIds.Except(pool?.PersonIds ?? []).Any(x => !eligible.Contains(x)))
            throw new HiringValidationException("hiring.interviewer.member-unavailable");
        if (pool is null)
        {
            pool = OpeningInterviewerPool.Create(db.RequiredOrganization, opening.Id);
            db.OpeningInterviewerPools.Add(pool);
        }

        pool.ReplaceMembers(request);
        var detail = await GetPoolDetailAsync(opening, pool, cancellationToken);

        // Opening history has a broader audience than the registry: record membership and coverage only,
        // never profile notes, technology labels or qualification context.
        StageHistory(
            "opening",
            opening.Id,
            InterviewerAuthorization.PoolHistoryAction,
            new
            {
                Pool = new
                {
                    detail.Version,
                    Members = detail
                        .Members.Select(member => new
                        {
                            member.PersonId,
                            member.PersonSlug,
                            member.DisplayName,
                            member.IsActive,
                        })
                        .ToArray(),
                    detail.Coverage,
                },
            }
        );
        await SaveChangesAsync(cancellationToken);
        return detail;
    }

    private async Task<Opening> GetRequiredOpeningAsync(
        string slug,
        CancellationToken cancellationToken
    ) =>
        await OpeningsQueries
            .ForSlug(db, slug)
            .AsNoTracking()
            .AsSplitQuery()
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new OpeningNotFoundException();

    private async Task<OpeningInterviewerPoolDetail> GetPoolDetailAsync(
        Opening opening,
        OpeningInterviewerPool? pool,
        CancellationToken cancellationToken
    )
    {
        var source = await sources.ResolveAsync(opening.ToDraft(), cancellationToken);
        var profiles = await InterviewerQueries
            .ExpertiseFor(db, pool?.PersonIds ?? [])
            .ToArrayAsync(cancellationToken);
        var members = (await GetProfileDetailsAsync(profiles, cancellationToken))
            .Select(ToMember)
            .OrderBy(x => x.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.PersonId)
            .ToArray();
        return new(
            pool?.Version ?? 0,
            members,
            InterviewerCoverage.Resolve(opening.ToDraft(), source, members)
        );
    }

    private static OpeningInterviewerMember ToMember(InterviewerExpertiseDetail profile) =>
        new(
            profile.PersonId,
            profile.PersonSlug,
            profile.DisplayName,
            profile.IsAvailable && profile.IsAcceptingInterviews,
            profile
        );
}
