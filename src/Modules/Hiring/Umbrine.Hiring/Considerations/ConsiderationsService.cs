using System.Collections.Frozen;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Contracts;
using Umbrine.Hiring.Candidates;
using Umbrine.Hiring.Considerations.Preparation;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Openings;
using Umbrine.Hiring.OpeningTypes;
using Umbrine.Hiring.Persistence;
using Umbrine.Hiring.Workflows;

namespace Umbrine.Hiring.Considerations;

internal sealed class ConsiderationsService(
    HiringDbContext db,
    CandidateAuthorization authorization,
    OpeningAuthorization openingAuthorization,
    CandidateAudit audit,
    CriterionAuthorization criteriaAuthorization,
    OpeningTypeAuthorization typeAuthorization,
    InterviewPreparationAccess preparationAccess,
    TimeProvider clock
) : IConsiderationsService
{
    private static readonly FrozenSet<string> PreparationHistory = FrozenSet.Create(
        InterviewPreparationAccess.HistoryAction
    );

    public async Task<PagedResult<ConsiderationSummary>> ListAsync(
        PageRequest page,
        string? search,
        string? candidateSlug,
        string? openingSlug,
        string? state,
        string? sort,
        bool descending,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewConsiderationsAsync(cancellationToken);
        await openingAuthorization.EnsureCanViewOpeningsAsync(cancellationToken);
        var offset = page.Offset;
        if (sort is not (null or "" or "name"))
            throw new HiringValidationException("collection.sort.invalid");
        var actor = authorization.CurrentUserId;
        var viewAll = await authorization.CanViewAllConsiderationsAsync(cancellationToken);
        var workflows = db.Set<HiringPipelineCase>().AsNoTracking().IgnoreAutoIncludes();
        var listedIds = HiringPipelineAccess.ListedConsiderationIds(workflows, actor);
        var visible = db
            .Considerations.AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(item => viewAll || item.OwnerId == actor || listedIds.Contains(item.Id));
        visible = state switch
        {
            null or "" or "active" => visible.Where(x => !x.IsArchived),
            "archived" => visible.Where(x => x.IsArchived),
            "all" => visible,
            _ => throw new HiringValidationException("collection.filter.invalid"),
        };
        var query =
            from item in visible
            join candidate in db.Candidates on item.CandidateId equals candidate.Id
            join opening in db.Openings.IgnoreAutoIncludes() on item.OpeningId equals opening.Id
            join workflow in workflows on item.Id equals workflow.ConsiderationId into pipelines
            from workflow in pipelines.DefaultIfEmpty()
            select new
            {
                Workflow = workflow,
                Item = item,
                Candidate = candidate,
                Opening = opening,
            };
        if (!string.IsNullOrEmpty(candidateSlug))
            query = query.Where(x => x.Candidate.Slug == candidateSlug);
        if (!string.IsNullOrEmpty(openingSlug))
        {
            var matchingOpenings = OpeningsQueries.ForSlug(db, openingSlug).Select(x => x.Id);
            query = query.Where(x => matchingOpenings.Contains(x.Opening.Id));
        }

        if (search?.Length > 200)
            throw new HiringValidationException("collection.search.too-long");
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
            query = query.Where(x =>
                EF.Functions.ILike(x.Candidate.Name, pattern, "\\")
                || EF.Functions.ILike(x.Opening.Name, pattern, "\\")
            );
        }

        var count = await query.CountAsync(cancellationToken);
        var ordered = descending
            ? query.OrderByDescending(x =>
                candidateSlug != null ? x.Opening.Name : x.Candidate.Name
            )
            : query.OrderBy(x => candidateSlug != null ? x.Opening.Name : x.Candidate.Name);
        var rows = await ordered
            .ThenBy(x => x.Item.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .Select(x => new ConsiderationSummary(
                x.Item.Slug,
                x.Candidate.Name,
                x.Candidate.Slug,
                x.Opening.Name,
                x.Opening.CodeSlug ?? x.Opening.Slug,
                x.Item.IsArchived
            )
            {
                ScreeningOutcome =
                    (!viewAll && x.Item.OwnerId != actor) || x.Item.ScreeningDecision == null
                        ? null
                        : x.Item.ScreeningDecision.Outcome,
                WorkflowState = x.Workflow == null ? null : x.Workflow.State.ToString(),
                WorkflowStage =
                    x.Workflow == null
                        ? null
                        : db.Set<HiringWorkflowRevision>()
                            .IgnoreAutoIncludes()
                            .Where(template =>
                                template.TemplateId == x.Workflow.TemplateId
                                && template.Revision == x.Workflow.Revision
                            )
                            .SelectMany(template => template.Stages)
                            .Where(stage => stage.Position == x.Workflow.StagePosition)
                            .Select(stage => stage.Name)
                            .FirstOrDefault(),
            })
            .ToArrayAsync(cancellationToken);
        return new(rows, page.PageIndex, page.PageSize, count);
    }

    public async Task<ConsiderationDetail> CreateAsync(
        CreateConsideration request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainConsiderationsAsync(cancellationToken);
        await openingAuthorization.EnsureCanViewOpeningsAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await CandidateQueries.LockAsync(db, request.CandidateSlug, cancellationToken);
        var candidate = await db
            .Candidates.AsNoTracking()
            .SingleAsync(x => x.Slug == request.CandidateSlug, cancellationToken);
        if (candidate.IsArchived)
            throw new HiringConflictException();
        var opening = await OpeningsQueries
            .ForSlug(db, request.OpeningSlug)
            .AsSplitQuery()
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new OpeningNotFoundException();
        var row = Consideration.Create(
            db.RequiredOrganization,
            candidate.Id,
            opening.Id,
            authorization.CurrentUserId,
            clock.GetUtcNow(),
            candidate.CvText,
            request.IncludeBackgroundNotes,
            candidate.BackgroundNotes
        );
        db.Considerations.Add(row);
        var result = ToDetail(row, candidate, opening);
        audit.Stage("consideration", row.Id, "consideration.created", result);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException error)
            when (error.GetBaseException()
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            )
        {
            throw new HiringConflictException();
        }

        return result;
    }

    public async Task<ConsiderationDetail> RegisterCandidateAsync(
        RegisterCandidateForOpening request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainCandidatesAsync(cancellationToken);
        await authorization.EnsureCanMaintainConsiderationsAsync(cancellationToken);
        await openingAuthorization.EnsureCanViewOpeningsAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(request.Profile?.Name))
            throw new HiringValidationException("hiring.candidate.invalid");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var opening = await OpeningsQueries
            .ForSlug(db, request.OpeningSlug)
            .IgnoreAutoIncludes()
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new OpeningNotFoundException();
        var candidate = Candidate.Create(db.RequiredOrganization, clock.GetUtcNow());
        candidate.Save(new(request.Profile, candidate.Version));
        candidate.SaveSources(new(request.Sources, candidate.Version));
        var row = Consideration.Create(
            db.RequiredOrganization,
            candidate.Id,
            opening.Id,
            authorization.CurrentUserId,
            clock.GetUtcNow(),
            candidate.CvText,
            request.IncludeBackgroundNotes,
            candidate.BackgroundNotes
        );
        db.Candidates.Add(candidate);
        db.Considerations.Add(row);
        var result = ToDetail(row, candidate, opening);
        audit.Stage("candidate", candidate.Id, "candidate.created", candidate.ToDetail());
        audit.Stage("consideration", row.Id, "consideration.created", result);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<ConsiderationDetail> RefreshCvAsync(
        string considerationSlug,
        RefreshCandidateCv request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainConsiderationsAsync(cancellationToken);
        var row = await GetVisibleAsync(considerationSlug, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var candidateSlug = await db
            .Candidates.Where(x => x.Id == row.CandidateId)
            .Select(x => x.Slug)
            .SingleAsync(cancellationToken);
        await CandidateQueries.LockAsync(db, candidateSlug, cancellationToken);
        var candidate = await db
            .Candidates.AsNoTracking()
            .SingleAsync(x => x.Id == row.CandidateId, cancellationToken);
        candidate.EnsureVersion(request.ExpectedCandidateVersion);
        row.RefreshCv(candidate.CvText, request.ExpectedVersion);
        var result = await ToDetailAsync(row, cancellationToken);
        audit.Stage("consideration", row.Id, "consideration.cv-refreshed", result);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HiringConflictException();
        }

        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<ConsiderationDetail> SelectBackgroundAsync(
        string considerationSlug,
        SelectCandidateBackground request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainConsiderationsAsync(cancellationToken);
        var row = await GetVisibleAsync(considerationSlug, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var candidateSlug = await db
            .Candidates.Where(x => x.Id == row.CandidateId)
            .Select(x => x.Slug)
            .SingleAsync(cancellationToken);
        await CandidateQueries.LockAsync(db, candidateSlug, cancellationToken);
        var candidate = await db
            .Candidates.AsNoTracking()
            .SingleAsync(x => x.Id == row.CandidateId, cancellationToken);
        candidate.EnsureVersion(request.ExpectedCandidateVersion);
        row.SelectBackground(request.Include, candidate.BackgroundNotes, request.ExpectedVersion);
        var result = await ToDetailAsync(row, cancellationToken);
        audit.Stage(
            "consideration",
            row.Id,
            request.Include
                ? "consideration.background-selected"
                : "consideration.background-removed",
            result
        );
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HiringConflictException();
        }

        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<ConsiderationDetail> GetAsync(
        string considerationSlug,
        CancellationToken cancellationToken
    )
    {
        var row = await GetVisibleAsync(considerationSlug, cancellationToken);
        return await ToDetailAsync(row, cancellationToken);
    }

    public async Task<ConsiderationDetail> SaveScreeningNotesAsync(
        string considerationSlug,
        SaveScreeningNotes request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainConsiderationsAsync(cancellationToken);
        var row = await GetVisibleAsync(considerationSlug, cancellationToken);
        row.SaveScreeningNotes(request);
        return await PersistAsync(row, "consideration.context-saved", cancellationToken);
    }

    public async Task<ConsiderationDetail> SetArchivedAsync(
        string considerationSlug,
        ArchiveHiringRecord request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainConsiderationsAsync(cancellationToken);
        var row = await GetVisibleAsync(considerationSlug, cancellationToken);
        row.SetArchived(request);
        return await PersistAsync(
            row,
            request.IsArchived ? "consideration.archived" : "consideration.restored",
            cancellationToken
        );
    }

    public async Task<PagedResult<CandidateHistoryEntry>> GetHistoryAsync(
        string considerationSlug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var row = await GetVisibleAsync(considerationSlug, cancellationToken);
        await criteriaAuthorization.EnsureCanViewCriteriaAsync(cancellationToken);
        await typeAuthorization.EnsureCanViewOpeningTypesAsync(cancellationToken);

        // Preparation snapshots follow the live preparation audience, not the broader case-history one.
        var withheld = await preparationAccess.CanViewAsync(cancellationToken)
            ? FrozenSet<string>.Empty
            : PreparationHistory;
        return await audit.ReadAsync("consideration", row.Id, page, withheld, cancellationToken);
    }

    private async Task<Consideration> GetVisibleAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewConsiderationsAsync(cancellationToken);
        await openingAuthorization.EnsureCanViewOpeningsAsync(cancellationToken);
        return await ConsiderationQueries.GetRequiredAsync(
            db,
            slug,
            authorization.CurrentUserId,
            await authorization.CanViewAllConsiderationsAsync(cancellationToken),
            cancellationToken
        );
    }

    private async Task<ConsiderationDetail> PersistAsync(
        Consideration row,
        string action,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var result = await ToDetailAsync(row, cancellationToken);
        audit.Stage("consideration", row.Id, action, result);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HiringConflictException();
        }

        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private async Task<ConsiderationDetail> ToDetailAsync(
        Consideration row,
        CancellationToken cancellationToken
    ) =>
        ToDetail(
            row,
            await db
                .Candidates.AsNoTracking()
                .SingleAsync(x => x.Id == row.CandidateId, cancellationToken),
            await db
                .Openings.IgnoreAutoIncludes()
                .SingleAsync(x => x.Id == row.OpeningId, cancellationToken)
        );

    private static ConsiderationDetail ToDetail(
        Consideration row,
        Candidate candidate,
        Opening opening
    ) =>
        new(
            row.Slug,
            row.Version,
            candidate.ToSummary(),
            new(opening.UrlSlug, opening.Name) { Code = opening.Code },
            new(row.CvText, row.ScreeningNotes) { BackgroundNotes = row.BackgroundNotes },
            row.IsArchived
        )
        {
            ScreeningOutcome = row.ScreeningDecision?.Outcome,
            UsesCandidateBackgroundNotes = row.UsesCandidateBackgroundNotes,
            HasDifferentCandidateCv = row.CvText != candidate.CvText,
            CandidateVersion = candidate.Version,
        };
}
