using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.ReportingLines;

namespace Umbrine.Personnel.Onboarding;

internal sealed partial class OnboardingCases
{
    async Task<IReadOnlyList<OnboardingInboxItem>> IOnboardingInbox.ListAsync(
        CancellationToken cancellationToken
    )
    {
        var userId = await RequireActiveAssigneeAsync(cancellationToken);
        return await (
            from activity in db.OnboardingActivities.AsNoTracking()
            join item in db.OnboardingCases.AsNoTracking() on activity.CaseId equals item.Id
            join person in db.People.AsNoTracking() on item.PersonId equals person.Id
            where
                item.State == OnboardingState.Active
                && activity.AssigneeId == userId
                && activity.CompletedAt == null
                && person.RecordedProfile != null
            orderby activity.DueOn, activity.Id
            select new OnboardingInboxItem(
                activity.Id,
                person.Slug,
                person.RecordedProfile!.DisplayName,
                activity.Title,
                activity.DueOn,
                activity.Kind
            )
        ).ToArrayAsync(cancellationToken);
    }

    public async Task ConfirmExternalAsync(Guid activityId, CancellationToken cancellationToken)
    {
        var userId = await RequireActiveAssigneeAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await ReportingLineChangeLock.AcquireAsync(db, cancellationToken);
        var item =
            await db
                .OnboardingCases.Include(item => item.Activities)
                .SingleOrDefaultAsync(
                    item =>
                        item.Activities.Any(activity =>
                            activity.Id == activityId && activity.AssigneeId == userId
                        ),
                    cancellationToken
                )
            ?? throw new OnboardingNotFoundException();
        if (item.ConfirmExternal(activityId, userId, clock.GetUtcNow()))
        {
            var activity = item.Activities.Single(x => x.Id == activityId);
            audit.Stage(
                OnboardingAudit.CaseSubject,
                item.Id,
                "onboarding.external-confirmed",
                new OnboardingAudit.Details(activity.Title)
            );
            await SaveAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<Guid> RequireActiveAssigneeAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (await directory.FindAsync(userId, cancellationToken) is not { IsActive: true })
            throw new AccessDeniedException();

        return userId;
    }
}
