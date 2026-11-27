using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.ReportingLines;

namespace Umbrine.Personnel.Checklists;

internal sealed partial class ChecklistCases
{
    public async Task<IReadOnlyList<ChecklistInboxItem>> ListAsync(
        CancellationToken cancellationToken
    )
    {
        var userId = await RequireActiveAssigneeAsync(cancellationToken);
        var items = await ListPendingAssignmentsAsync(userId, cancellationToken);
        return items.Select(item => item.Item).ToArray();
    }

    public async Task<ChecklistInboxItem> GetPendingAsync(
        Guid activityId,
        CancellationToken cancellationToken
    )
    {
        var userId = await RequireActiveAssigneeAsync(cancellationToken);
        var items = await ListPendingAssignmentsAsync(userId, cancellationToken, activityId);
        return items.SingleOrDefault()?.Item ?? throw new ChecklistNotFoundException();
    }

    /// <summary>Reads pending work for an assignee whose membership has already been checked.</summary>
    internal Task<PendingChecklistAssignment[]> ListPendingAssignmentsAsync(
        Guid userId,
        CancellationToken cancellationToken,
        Guid? activityId = null
    ) =>
        (
            from activity in db.ChecklistActivities.AsNoTracking()
            join item in db.ChecklistCases.AsNoTracking() on activity.CaseId equals item.Id
            join person in db.People.AsNoTracking() on item.PersonId equals person.Id
            where
                item.Purpose == purpose
                && item.State == ChecklistState.Active
                && activity.AssigneeId == userId
                && activity.CompletedAt == null
                && person.RecordedProfile != null
                && (activityId == null || activity.Id == activityId)
            orderby activity.DueOn, activity.Id
            select new PendingChecklistAssignment(
                new ChecklistInboxItem(
                    activity.Id,
                    person.Slug,
                    person.RecordedProfile!.DisplayName,
                    activity.Title,
                    activity.DueOn,
                    activity.Kind
                ),
                activity.AssignmentOccurrence,
                activity.AssignmentOpenedAt
            )
        ).ToArrayAsync(cancellationToken);

    internal sealed record PendingChecklistAssignment(
        ChecklistInboxItem Item,
        long Occurrence,
        DateTimeOffset? OpenedAt
    );

    public async Task ConfirmExternalAsync(Guid activityId, CancellationToken cancellationToken)
    {
        var userId = await RequireActiveAssigneeAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await ReportingLineChangeLock.AcquireAsync(db, cancellationToken);
        var item =
            await db
                .ChecklistCases.Include(item => item.Activities)
                .SingleOrDefaultAsync(
                    item =>
                        item.Purpose == purpose
                        && item.Activities.Any(activity =>
                            activity.Id == activityId && activity.AssigneeId == userId
                        ),
                    cancellationToken
                )
            ?? throw new ChecklistNotFoundException();
        if (item.ConfirmExternal(activityId, userId, clock.GetUtcNow()))
        {
            var activity = item.Activities.Single(x => x.Id == activityId);
            audit.Stage(
                ChecklistAudit.CaseSubject(purpose),
                item.Id,
                $"{purpose.AuditPrefix()}.external-confirmed",
                new ChecklistAudit.Details(activity.Title)
            );
            await SaveAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    internal async Task<Guid> RequireActiveAssigneeAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (await directory.FindAsync(userId, cancellationToken) is not { IsActive: true })
            throw new AccessDeniedException();

        return userId;
    }
}
