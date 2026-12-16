using System.Security.Cryptography;
using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Probation;

internal sealed partial class Probations(
    PersonnelDbContext db,
    IBusinessPermissions permissions,
    IActorContextAccessor actors,
    IOrganizationMemberDirectory members,
    IPersonnelResponsibilities responsibilities,
    IJobProfileDirectory profiles,
    ISupportingPerformanceReviews supportingReviews,
    TimeProvider clock,
    IOrganizationAccess organizations
) : IProbations
{
    private sealed record Actor(Guid Id, string Name, IReadOnlyCollection<string> Grants)
    {
        public bool Has(string permission) => Grants.Contains(permission);

        public bool CanWorkCases =>
            Has(ProbationPermissions.Prepare)
            || Has(ProbationPermissions.Decide)
            || Has(ProbationPermissions.Extend)
            || Has(ProbationPermissions.Cancel);

        public void Require(string permission)
        {
            if (!Has(permission))
                throw new AccessDeniedException();
        }
    }

    // AccountIds holds every account that is or was linked to the person. UserId is the current
    // link for self-service; separation-of-duties checks use the complete set.
    private sealed record Subject(
        Guid Id,
        string Slug,
        string Name,
        Guid? UserId,
        Guid[] HrUserIds,
        IReadOnlySet<Guid> AccountIds
    )
    {
        public bool IsRepresentedBy(Guid userId) => AccountIds.Contains(userId);
    }

    private sealed record HistoryData(
        string ActorName,
        long Version,
        string? Note = null,
        string? EvidenceUrl = null,
        DateOnly? PreviousEndOn = null,
        DateOnly? EndOn = null,
        ProbationOutcome? Outcome = null,
        ProbationCaseSetup? Setup = null,
        ProbationPreset? AppliedPreset = null,
        Guid? ReviewId = null,
        Guid? ReplacedReviewId = null,
        bool NotifyEmployee = false
    );

    private IQueryable<PersonRow> RecordedPeople =>
        db.People.AsNoTracking().IgnoreAutoIncludes().Where(x => x.RecordedProfile != null);

    public async Task<IReadOnlyList<ProbationCaseSummary>> ListAsync(
        CancellationToken cancellationToken
    )
    {
        var actor = await GetActorAsync(cancellationToken);
        var ownRecords = PeopleQueries.SubjectPersonIds(db, actor.Id);
        return await (
            from item in db.ProbationCases.AsNoTracking()
            join person in RecordedPeople on item.PersonId equals person.Id
            where
                person.LinkedUserId == actor.Id
                || actor.CanWorkCases
                    && person.ResponsibleHrUserIds.Contains(actor.Id)
                    && !ownRecords.Contains(person.Id)
            orderby item.StartOn descending, item.Id descending
            select new ProbationCaseSummary(
                item.Id,
                person.RecordedProfile!.DisplayName,
                item.StartOn,
                item.EndOn,
                item.State,
                item.Outcome,
                person.LinkedUserId == actor.Id
            )
        ).ToArrayAsync(cancellationToken);
    }

    public async Task<ProbationCaseDetail> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var actor = await GetActorAsync(cancellationToken);
        var row = await db
            .ProbationCases.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new ProbationNotFoundException();
        var subject = await GetSubjectAsync(row.PersonId, cancellationToken);
        EnsureCanReadCase(actor, subject);
        return await GetDetailAsync(row, subject, actor, cancellationToken);
    }

    private async Task<ProbationCaseDetail> GetDetailAsync(
        ProbationCaseRow row,
        Subject subject,
        Actor actor,
        CancellationToken cancellationToken
    )
    {
        var isOwnCase = subject.UserId == actor.Id;
        var active = row.State == ProbationState.Active;
        var setup = row.ReadSetup();
        var review = setup.Plan.Review;
        var (reviewId, reviewState, _) = await FindSupportingReviewAsync(row, cancellationToken);
        var canEditSetup = active && actor.Has(ProbationPermissions.Prepare);
        var canEditReview = canEditSetup && reviewState is null or PerformanceReviewState.Cancelled;
        var mentor = setup.MentorUserId is { } mentorId
            ? await members.FindAsync(mentorId, cancellationToken)
            : null;
        var key = row.Id.ToString("D");
        var history = await db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(x =>
                x.SubjectType == "probation-case"
                && x.SubjectKey == key
                && (
                    !isOwnCase
                    || x.Action != "probation.setup-revised"
                        && x.Action != "probation.review-prepared"
                )
            )
            .OrderBy(x => x.OccurredAt)
            .ThenBy(x => x.Id)
            .ToArrayAsync(cancellationToken);
        ProbationPreset? appliedPreset = null;
        var visibleHistory = new List<ProbationHistoryEntry>(history.Length);
        foreach (var entry in history)
        {
            var data = entry.Details.Deserialize<HistoryData>()!;
            appliedPreset ??= data.AppliedPreset;
            visibleHistory.Add(
                new(
                    entry.Id,
                    entry.OccurredAt,
                    data.ActorName,
                    entry.Action,
                    data.Note,
                    data.EvidenceUrl,
                    data.PreviousEndOn,
                    data.EndOn,
                    data.Outcome,
                    isOwnCase ? null : data.Setup
                )
            );
        }

        return new(
            new(row.Id, subject.Name, row.StartOn, row.EndOn, row.State, row.Outcome, isOwnCase),
            row.Version,
            row.OriginalEndOn,
            setup.Plan.Expectations,
            setup
                .Plan.CheckIns.OrderBy(x => x.Day)
                .Select(x => new ProbationDatedCheckIn(x.Name, row.StartOn.AddDays(x.Day - 1)))
                .ToArray(),
            mentor?.DisplayName,
            reviewState is not null
            && (
                !isOwnCase
                || reviewState
                    is not (PerformanceReviewState.Draft or PerformanceReviewState.Cancelled)
            )
                ? reviewId
                : null,
            active && reviewState == PerformanceReviewState.Closed,
            active && isOwnCase,
            visibleHistory,
            isOwnCase
                ? null
                : new(
                    appliedPreset
                        ?? throw new InvalidOperationException(
                            "The applied probation preset is missing from history."
                        ),
                    setup,
                    row.EndOn.AddDays(-review.PreparationLeadDays),
                    row.EndOn.AddDays(review.DueOffsetDays),
                    canEditSetup,
                    canEditReview,
                    canEditReview && actor.Has(PerformanceReviewPermissions.Prepare),
                    active
                        && actor.Has(ProbationPermissions.Decide)
                        && reviewState == PerformanceReviewState.Closed,
                    active && actor.Has(ProbationPermissions.Extend),
                    active && actor.Has(ProbationPermissions.Cancel)
                )
        );
    }

    private async Task<PerformanceReviewState?> GetSupportingReviewStateAsync(
        ProbationCaseRow row,
        CancellationToken cancellationToken
    ) => (await FindSupportingReviewAsync(row, cancellationToken)).State;

    private async Task<(
        Guid Id,
        PerformanceReviewState? State,
        DateTimeOffset? ClosedAt
    )> FindSupportingReviewAsync(ProbationCaseRow row, CancellationToken cancellationToken)
    {
        var reviewId = row.SupportingReviewId ?? NextReviewId(row.Id);
        var state = await supportingReviews.FindStatusAsync(
            reviewId,
            row.PersonId,
            cancellationToken
        );
        if (state?.State == PerformanceReviewState.Cancelled)
        {
            var replacementId = NextReviewId(reviewId);
            var replacement = await supportingReviews.FindStatusAsync(
                replacementId,
                row.PersonId,
                cancellationToken
            );
            if (replacement is not null)
                return (replacementId, replacement.State, replacement.ClosedAt);
        }

        return (reviewId, state?.State, state?.ClosedAt);
    }

    // A retry can locate the Growth draft if Growth commits before Personnel records the link.
    private static Guid NextReviewId(Guid key) =>
        new(SHA256.HashData(key.ToByteArray()).AsSpan(0, 16));

    private async Task<Actor> GetActorAsync(CancellationToken cancellationToken)
    {
        var actor = actors.Current.RequireIdentifiedActor();
        if (actor.Kind != ActorKind.Human || !Guid.TryParse(actor.Id!.Value, out var id))
            throw new AccessDeniedException();

        var member = await members.FindAsync(id, cancellationToken);
        if (member is not { IsActive: true })
            throw new AccessDeniedException();

        return new(
            id,
            member.DisplayName,
            (await permissions.ListMineAsync(cancellationToken)).ToArray()
        );
    }

    private async Task<Subject> GetSubjectAsync(Guid id, CancellationToken cancellationToken)
    {
        var subject = await RecordedPeople
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id,
                x.Slug,
                x.RecordedProfile!.DisplayName,
                x.LinkedUserId,
                x.ResponsibleHrUserIds,
            })
            .SingleAsync(cancellationToken);
        var accounts = await PeopleQueries.SubjectAccountIdsAsync(db, id, cancellationToken);

        return new(
            subject.Id,
            subject.Slug,
            subject.DisplayName,
            subject.LinkedUserId,
            subject.ResponsibleHrUserIds,
            accounts
        );
    }

    private static void EnsureCanReadCase(Actor actor, Subject subject)
    {
        if (
            subject.UserId != actor.Id
            && !(
                actor.CanWorkCases
                && subject.HrUserIds.Contains(actor.Id)
                && !subject.IsRepresentedBy(actor.Id)
            )
        )
            throw new ProbationNotFoundException();
    }

    private static void EnsureAssignedHr(Actor actor, Subject subject, string permission)
    {
        actor.Require(permission);
        if (subject.IsRepresentedBy(actor.Id) || !subject.HrUserIds.Contains(actor.Id))
            throw new AccessDeniedException();
    }

    private async Task<(ProbationCaseRow Row, Subject Subject, Actor Actor)> LockCaseAsync(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM personnel.probation_cases WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {id} FOR UPDATE",
            cancellationToken
        );
        var tracked = db.ProbationCases.Local.SingleOrDefault(x => x.Id == id);
        if (tracked is not null)
            db.Entry(tracked).State = EntityState.Detached;

        var row = await db.ProbationCases.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new ProbationNotFoundException();

        await db.LockPersonAsync(row.PersonId, cancellationToken);
        var subject = await GetSubjectAsync(row.PersonId, cancellationToken);
        var actor = await GetActorAsync(cancellationToken);
        EnsureCanReadCase(actor, subject);
        return (row, subject, actor);
    }

    private void StageAudit(string subject, Guid id, string action, object data)
    {
        var now = clock.GetUtcNow();
        new EfAudit<PersonnelDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                actors.Current,
                "personnel",
                action,
                subject,
                id.ToString("D"),
                "accepted",
                1,
                JsonSerializer.SerializeToElement(data, data.GetType()),
                tenantKey: db.RequiredOrganization.ToString("D")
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
            throw new PersonnelConflictException();
        }
    }
}
