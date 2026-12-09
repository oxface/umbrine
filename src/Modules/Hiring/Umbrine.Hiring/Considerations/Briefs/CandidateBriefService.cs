using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Candidates;
using Umbrine.Hiring.Considerations.Briefs.Authoring;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Briefs;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Openings;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Considerations.Briefs;

internal sealed class CandidateBriefService(
    HiringDbContext db,
    CandidateAuthorization authorization,
    ICandidatesService candidates,
    IOpeningsService openings,
    OpeningSources sources,
    CandidateAudit audit
) : ICandidateBriefService, ICandidateBriefAuthoring
{
    public async Task<CandidateBriefDetail> GetAsync(
        string considerationSlug,
        CancellationToken cancellationToken
    ) => ToDetail(await ReadTargetAsync(considerationSlug, cancellationToken));

    /// <summary>Reads the brief for the Workflow's application-review stage, additionally admitting the case's coordinator.</summary>
    /// <remarks>Requires consideration viewing authority. Used only by <see cref="Umbrine.Hiring.Considerations.Screening.IPipelineScreeningRead"/>; the public read keeps its owner-or-view-all scope.</remarks>
    internal async Task<CandidateBriefDetail> GetForCoordinatorAsync(
        string considerationSlug,
        CancellationToken cancellationToken
    ) =>
        ToDetail(
            await ReadTargetAsync(
                considerationSlug,
                ConsiderationQueries.VisibleToCoordinator,
                cancellationToken
            )
        );

    public async Task<CandidateBriefTarget> GetTargetAsync(
        string considerationSlug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainConsiderationsAsync(cancellationToken);
        var target = await ReadTargetAsync(considerationSlug, cancellationToken);
        target.Consideration.EnsureEditable(target.Version);
        return target;
    }

    public async Task<CandidateBriefDetail> SaveAsync(
        string considerationSlug,
        SaveCandidateBrief request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainConsiderationsAsync(cancellationToken);
        // Authorize before taking any source locks.
        var target = await GetTargetAsync(considerationSlug, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await ConsiderationQueries.LockContextAsync(db, considerationSlug, cancellationToken);
        await OpeningsQueries.LockAsync(db, target.Opening.Slug, cancellationToken);
        await sources.LockAsync([target.Opening.Draft], cancellationToken);
        target = await ReadTargetAsync(considerationSlug, cancellationToken);
        if (target.SourceVersion != request.ExpectedSourceVersion)
            throw new HiringConflictException();
        var result = await SaveContentAsync(
            target,
            request.Content,
            request.ExpectedVersion,
            null,
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<CandidateBriefDetail> ApplyProposalAsync(
        CandidateBriefTarget target,
        CandidateBriefContent proposal,
        Guid conversationId,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainConsiderationsAsync(cancellationToken);
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Candidate brief adoption requires a transaction.");
        return await SaveContentAsync(
            target,
            proposal,
            target.Version,
            conversationId,
            cancellationToken
        );
    }

    private async Task<CandidateBriefDetail> SaveContentAsync(
        CandidateBriefTarget target,
        CandidateBriefContent content,
        long expectedVersion,
        Guid? conversationId,
        CancellationToken cancellationToken
    )
    {
        CandidateBriefRules.ValidateReferences(content, target.Opening, target.Sources);
        var row = await db.Considerations.SingleAsync(
            x => x.Id == target.ConsiderationId,
            cancellationToken
        );
        row.SaveBrief(content, target.SourceVersion, expectedVersion);
        var result = ToDetail(target with { Consideration = row });
        audit.Stage(
            "consideration",
            target.ConsiderationId,
            conversationId is null ? "consideration.brief-saved" : "consideration.brief-applied",
            new
            {
                Brief = result.Content,
                result.SourceVersion,
                result.Version,
                ProposalSource = conversationId,
                CandidateName = target.Candidate.Profile.Name,
                CandidateVersion = target.Candidate.Version,
                Sources = target.Sources,
                Opening = target.Opening,
            }
        );
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HiringConflictException();
        }

        return result;
    }

    private Task<CandidateBriefTarget> ReadTargetAsync(
        string slug,
        CancellationToken cancellationToken
    ) => ReadTargetAsync(slug, ConsiderationQueries.Visible, cancellationToken);

    private async Task<CandidateBriefTarget> ReadTargetAsync(
        string slug,
        Func<HiringDbContext, Guid, bool, IQueryable<Consideration>> visible,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewConsiderationsAsync(cancellationToken);
        var row = await visible(
                db,
                authorization.CurrentUserId,
                await authorization.CanViewAllConsiderationsAsync(cancellationToken)
            )
            .AsNoTracking()
            .AsSplitQuery()
            .SingleOrDefaultAsync(x => x.Slug == slug, cancellationToken)
            ?? throw new ConsiderationNotFoundException();
        var candidateSlug = await db
            .Candidates.Where(x => x.Id == row.CandidateId)
            .Select(x => x.Slug)
            .SingleAsync(cancellationToken);
        var openingSlug = await db
            .Openings.Where(x => x.Id == row.OpeningId)
            .Select(x => x.Slug)
            .SingleAsync(cancellationToken);
        return new(
            row,
            await candidates.GetAsync(candidateSlug, cancellationToken),
            await openings.GetAsync(openingSlug, cancellationToken)
        );
    }

    private static CandidateBriefDetail ToDetail(CandidateBriefTarget target) =>
        new(
            target.Consideration.Slug,
            target.Version,
            target.Content,
            target.SourceVersion,
            target.Consideration.BriefSourceVersion.Length > 0
                && target.Consideration.BriefSourceVersion != target.SourceVersion,
            target.Consideration.IsArchived,
            target.Candidate,
            target.Sources,
            target.Opening
        );
}
