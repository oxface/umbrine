using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Growth.Auditing;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Growth.Roadmaps;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Growth.AssessmentHistory;

internal sealed partial class HistoricalBaselines(
    GrowthDbContext db,
    RoadmapAuthorization ownAuthorization,
    IActorContextAccessor actors,
    IBusinessPermissions permissions,
    IOrganizationMemberDirectory members,
    IPersonnelDirectory people,
    IPersonnelResponsibilities responsibilities,
    GrowthAudit audit,
    TimeProvider clock
) : IMyHistoricalBaselines, IHistoricalBaselineReviews
{
    public async Task<IReadOnlyList<HistoricalBaselineSummary>> ListOwnAsync(
        string assessmentSlug,
        CancellationToken cancellationToken
    )
    {
        var person = await ownAuthorization.RequireSelfAsync(cancellationToken);
        var source =
            await db
                .HistoricalAssessments.AsNoTracking()
                .IgnoreAutoIncludes()
                .SingleOrDefaultAsync(
                    x => x.PersonId == person.Id && x.Slug == assessmentSlug,
                    cancellationToken
                )
            ?? throw new GrowthNotFoundException();
        var rows = await db
            .HistoricalBaselines.AsNoTracking()
            .Where(x => x.AssessmentId == source.Id && x.RequestedBy == person.UserId)
            .OrderByDescending(x => x.ConfirmedAt != null)
            .ThenByDescending(x => x.AssessmentVersion)
            .ToArrayAsync(cancellationToken);

        return rows.DistinctBy(x => x.SourceSkillKey)
            .Select(x => new HistoricalBaselineSummary(
                x.Id,
                x.SourceSkillKey,
                Status(x, source),
                x.Mapping
            ))
            .ToArray();
    }

    public async Task<HistoricalBaselineSummary> RequestAsync(
        string assessmentSlug,
        RequestHistoricalBaseline request,
        CancellationToken cancellationToken
    )
    {
        var person = await ownAuthorization.RequireSelfAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM growth.historical_assessments WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"PersonId\" = {person.Id} AND \"Slug\" = {assessmentSlug} FOR UPDATE",
            cancellationToken
        );
        var source =
            await db
                .HistoricalAssessments.AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.PersonId == person.Id && x.Slug == assessmentSlug,
                    cancellationToken
                )
            ?? throw new GrowthNotFoundException();
        source.EnsureVersion(request.ExpectedSourceVersion);
        if (
            await db.HistoricalBaselines.AnyAsync(
                x =>
                    x.AssessmentId == source.Id
                    && x.SourceSkillKey == request.SkillKey
                    && (x.AssessmentVersion == source.Version || x.ConfirmedAt != null),
                cancellationToken
            )
        )
            throw new GrowthConflictException();

        var row = new HistoricalBaseline(
            source,
            request.SkillKey,
            person.UserId!.Value,
            person.DisplayName,
            clock.GetUtcNow()
        );
        db.HistoricalBaselines.Add(row);
        RecordEvent(row, "historical-baseline.requested");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(row.Id, row.SourceSkillKey, HistoricalBaselineStatus.Pending, null);
    }

    public async Task<PagedResult<HistoricalBaselineReviewItem>> ListAssignedAsync(
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var actor = await ReviewerAsync(cancellationToken);
        var assigned = (
            await responsibilities.ListResponsiblePersonIdsAsync(actor.UserId, cancellationToken)
        ).ToArray();
        var query =
            from row in db.HistoricalBaselines.AsNoTracking()
            join source in db.HistoricalAssessments.IgnoreAutoIncludes()
                on row.AssessmentId equals source.Id
            where
                assigned.Contains(row.PersonId)
                && row.PersonId != actor.PersonId
                && row.RequestedBy != actor.UserId
                && (
                    row.ConfirmedAt != null
                    || (
                        source.State == HistoricalAssessmentState.Recorded
                        && source.Version == row.AssessmentVersion
                    )
                )
            select row;
        var count = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderBy(x => x.ConfirmedAt != null)
            .ThenByDescending(x => x.Id)
            .Skip(page.Offset)
            .Take(page.PageSize)
            .Select(x => new HistoricalBaselineReviewItem(
                x.Id,
                x.Version,
                x.PersonName,
                x.SourceName,
                x.AssessedOn,
                x.SourceSkillName,
                x.SourceRating,
                x.ConfirmedAt != null
                    ? HistoricalBaselineStatus.Confirmed
                    : HistoricalBaselineStatus.Pending
            ))
            .ToArrayAsync(cancellationToken);
        return new(rows, page.PageIndex, page.PageSize, count);
    }

    public async Task<HistoricalBaselineReview> GetAsync(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var actor = await ReviewerAsync(cancellationToken);
        var row = await RequiredRequestAsync(id, cancellationToken);
        await AdmitReviewAsync(row, actor, cancellationToken);
        var source = await SourceHeaderAsync(row.AssessmentId, cancellationToken);
        return VisibleReview(row, source);
    }

    public async Task<HistoricalBaselineReview> ConfirmAsync(
        Guid id,
        ConfirmHistoricalBaseline request,
        CancellationToken cancellationToken
    )
    {
        var actor = await ReviewerAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM growth.historical_baselines WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {id} FOR UPDATE",
            cancellationToken
        );
        var row = await RequiredRequestAsync(id, cancellationToken);
        await AdmitReviewAsync(row, actor, cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM growth.historical_assessments WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {row.AssessmentId} FOR SHARE",
            cancellationToken
        );
        var source = await SourceHeaderAsync(row.AssessmentId, cancellationToken);
        if (
            Status(row, source) != HistoricalBaselineStatus.Pending
            || row.Version != request.ExpectedVersion
        )
            throw new GrowthConflictException();

        var rubric =
            await ReadRubricAsync(request.SkillSlug, request.Revision, cancellationToken)
            ?? throw new GrowthValidationException("growth.baseline.published-rubric-required");
        var level =
            rubric.Levels.SingleOrDefault(x => x.Key == request.LevelKey)
            ?? throw new GrowthValidationException("growth.baseline.published-rubric-required");
        row.Confirm(
            source,
            request.ExpectedVersion,
            rubric,
            level,
            actor.UserId,
            actor.Name,
            clock.GetUtcNow()
        );
        RecordEvent(row, "historical-baseline.confirmed");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return VisibleReview(row, source);
    }

    private async Task<HistoricalBaseline> RequiredRequestAsync(
        Guid id,
        CancellationToken cancellationToken
    ) =>
        await db.HistoricalBaselines.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
        ?? throw new GrowthNotFoundException();

    private async Task<HistoricalAssessment> SourceHeaderAsync(
        Guid id,
        CancellationToken cancellationToken
    ) =>
        await db
            .HistoricalAssessments.AsNoTracking()
            .IgnoreAutoIncludes()
            .SingleAsync(x => x.Id == id, cancellationToken);

    private void RecordEvent(HistoricalBaseline row, string action) =>
        audit.Stage(
            "historical-baseline",
            row.Id,
            row.Version,
            action,
            new
            {
                row.PersonId,
                row.AssessmentId,
                row.AssessmentVersion,
                row.SourceSkillKey,
                row.AssessedOn,
                row.SourceRating,
                row.Mapping,
            }
        );

    private static HistoricalBaselineReview VisibleReview(
        HistoricalBaseline row,
        HistoricalAssessment source
    )
    {
        var status = Status(row, source);
        if (status == HistoricalBaselineStatus.SourceChanged)
            throw new GrowthNotFoundException();

        return new(row.Id, row.Version, row.PersonName, row.Evidence, status, row.Mapping);
    }

    private static HistoricalBaselineStatus Status(
        HistoricalBaseline row,
        HistoricalAssessment source
    )
    {
        if (row.ConfirmedAt is not null)
            return HistoricalBaselineStatus.Confirmed;

        return
            source.State == HistoricalAssessmentState.Recorded
            && source.Version == row.AssessmentVersion
            ? HistoricalBaselineStatus.Pending
            : HistoricalBaselineStatus.SourceChanged;
    }

    private sealed record Reviewer(Guid UserId, string Name, Guid? PersonId);

    private async Task<Reviewer> ReviewerAsync(CancellationToken cancellationToken)
    {
        if (
            !await permissions.IsAllowedAsync(
                HistoricalBaselinePermissions.Confirm,
                cancellationToken
            )
        )
            throw new AccessDeniedException();

        var actor = actors.Current.RequireIdentifiedActor();
        if (actor.Kind != ActorKind.Human || !Guid.TryParse(actor.Id!.Value, out var user))
            throw new AccessDeniedException();

        var member = await members.FindAsync(user, cancellationToken);
        if (member is not { IsActive: true })
            throw new AccessDeniedException();

        return new(
            user,
            member.DisplayName,
            (await people.FindByUserAsync(user, cancellationToken))?.Id
        );
    }

    private async Task AdmitReviewAsync(
        HistoricalBaseline row,
        Reviewer actor,
        CancellationToken cancellationToken
    )
    {
        if (
            row.RequestedBy == actor.UserId
            || row.PersonId == actor.PersonId
            || !await responsibilities.IsResponsibleHrAsync(
                row.PersonId,
                actor.UserId,
                cancellationToken
            )
        )
            throw new GrowthNotFoundException();
    }
}
