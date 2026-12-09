using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    public async Task<PerformanceReviewRecurrenceSettings> SettingsAsync(
        CancellationToken cancellationToken
    )
    {
        await ActorAsync(cancellationToken);
        var allowed = await permissions.ListMineAsync(cancellationToken);
        if (
            !allowed.Contains(PerformanceReviewPermissions.Prepare)
            && !allowed.Contains(PerformanceReviewPermissions.ConfigureRecurrence)
        )
            throw new AccessDeniedException();

        return RecurrenceSettings(await ReadRecurrenceSettingsAsync(cancellationToken));
    }

    public async Task<PerformanceReviewRecurrenceSettings> SaveSettingsAsync(
        SavePerformanceReviewRecurrence request,
        CancellationToken cancellationToken
    )
    {
        await ActorAsync(cancellationToken);
        if (
            !await permissions.IsAllowedAsync(
                PerformanceReviewPermissions.ConfigureRecurrence,
                cancellationToken
            )
        )
            throw new AccessDeniedException();

        var policy = new ReviewRecurrencePolicy(
            request.Enabled,
            request.IntervalMonths,
            request.PreparationLeadMonths
        );
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var settingsLock = $"review-recurrence:{db.RequiredOrganization:D}";
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({settingsLock}, 0))",
            cancellationToken
        );
        var existing = await db.ReviewRecurrenceSettings.SingleOrDefaultAsync(cancellationToken);
        var settings = existing ?? new ReviewRecurrenceSettings(db.RequiredOrganization);
        settings.Change(
            policy,
            request.CareerLevels ?? settings.CareerLevels,
            request.ExpectedVersion
        );
        if (existing is null)
            db.ReviewRecurrenceSettings.Add(settings);

        audit.Stage(
            "review-recurrence",
            settings.OrganizationId,
            settings.Version,
            "review.recurrence-changed",
            new
            {
                settings.Enabled,
                settings.IntervalMonths,
                settings.PreparationLeadMonths,
                settings.CareerLevels,
            }
        );
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return RecurrenceSettings(settings);
    }

    public async Task<PagedResult<PerformanceReviewScheduleEntry>> ListScheduleAsync(
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var (user, _) = await RequireReviewPreparerAsync(cancellationToken);
        var settings = await ReadRecurrenceSettingsAsync(cancellationToken);
        var rows = await AssignedScheduleAsync(user, settings, cancellationToken);
        return new(
            rows.Skip(page.Offset).Take(page.PageSize).ToArray(),
            page.PageIndex,
            page.PageSize,
            rows.Count
        );
    }

    public async Task<PerformanceReviewScheduleEntry> GetScheduleAsync(
        string personSlug,
        CancellationToken cancellationToken
    )
    {
        var (user, _) = await RequireReviewPreparerAsync(cancellationToken);
        var person = await ScheduledPersonAsync(personSlug, user, cancellationToken);
        var settings = await ReadRecurrenceSettingsAsync(cancellationToken);
        return (await ScheduleEntriesAsync([person], settings, cancellationToken)).Single();
    }

    public async Task<PerformanceReviewScheduleEntry> SaveFirstTargetAsync(
        string personSlug,
        SaveFirstPerformanceReviewTarget request,
        CancellationToken cancellationToken
    )
    {
        var (user, _) = await RequireReviewPreparerAsync(cancellationToken);
        var person = await ScheduledPersonAsync(personSlug, user, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockReviewPersonAsync(person.Id, cancellationToken);
        var settings = await ReadRecurrenceSettingsAsync(cancellationToken);
        var current = (await ScheduleEntriesAsync([person], settings, cancellationToken)).Single();
        if (!current.CadenceEnabled)
            throw new GrowthValidationException("growth.review-recurrence.disabled");
        if (current.LastClosedOn is not null)
            throw new GrowthValidationException("growth.review-recurrence.already-closed");

        var existing = await db.FirstReviewTargets.SingleOrDefaultAsync(
            x => x.PersonId == person.Id,
            cancellationToken
        );
        var target = existing ?? new FirstReviewTarget(db.RequiredOrganization, person.Id);
        target.Change(request.TargetOn, request.ExpectedVersion);
        if (existing is null)
            db.FirstReviewTargets.Add(target);

        audit.Stage(
            "first-review-target",
            person.Id,
            target.Version,
            "review.first-target-changed",
            new { target.TargetOn }
        );
        await db.SaveChangesAsync(cancellationToken);
        var updated = (await ScheduleEntriesAsync([person], settings, cancellationToken)).Single();
        await transaction.CommitAsync(cancellationToken);
        return updated;
    }

    public async Task<Guid> PrepareScheduledReviewAsync(
        string personSlug,
        CancellationToken cancellationToken
    )
    {
        var (user, name) = await RequireReviewPreparerAsync(cancellationToken);
        var person = await ScheduledPersonAsync(personSlug, user, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockReviewPersonAsync(person.Id, cancellationToken);
        var settings = await ReadRecurrenceSettingsAsync(cancellationToken);
        var entry = (await ScheduleEntriesAsync([person], settings, cancellationToken)).Single();
        if (entry.ReviewId is { } existing)
            return existing;

        if (entry.TargetOn is null && entry.PlannedMeetingOn is null)
            throw new GrowthValidationException("growth.review-recurrence.first-target-required");

        var draft = await StagePreparationAsync(
            Guid.CreateVersion7(clock.GetUtcNow()),
            person,
            user,
            name,
            cancellationToken
        );
        draft.EmployeePreparationPrivate = true;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return draft.Id;
    }

    internal async Task<IReadOnlyList<GrowthInboxItem>> PreparationRemindersAsync(
        CancellationToken cancellationToken
    )
    {
        var (_, rows) = await CurrentPreparationRemindersAsync(cancellationToken);
        return rows.Select(x => x.Item).ToArray();
    }

    internal async Task<(
        Guid UserId,
        IReadOnlyList<PreparationReminder> Items
    )> CurrentPreparationRemindersAsync(CancellationToken cancellationToken)
    {
        var (user, _) = await ActorAsync(cancellationToken);
        if (
            !await permissions.IsAllowedAsync(
                PerformanceReviewPermissions.Prepare,
                cancellationToken
            )
        )
            return (user, []);

        var settings = await ReadRecurrenceSettingsAsync(cancellationToken);
        if (!settings.Enabled && !settings.CareerLevels.Any(x => x.Enabled))
            return (user, []);

        var schedule = await AssignedScheduleAsync(user, settings, cancellationToken);
        var due = schedule
            .Where(x =>
                x.Status
                    is PerformanceReviewScheduleStatus.PreparationDue
                        or PerformanceReviewScheduleStatus.Overdue
            )
            .ToArray();
        var actionableAt = await PreparationActionableAtAsync(user, due, cancellationToken);
        var items = due.Select(x => new PreparationReminder(
                new(
                    x.Person.PersonId,
                    GrowthInboxAction.PreparePerformanceReview,
                    x.Person.Name,
                    "",
                    null,
                    null,
                    new(
                        x.Person.PersonSlug,
                        x.TargetOn!.Value,
                        x.Status == PerformanceReviewScheduleStatus.Overdue,
                        x.PrepareOn
                    )
                ),
                actionableAt[x.Person.PersonId]
            ))
            .ToArray();
        return (user, items);
    }

    /// <summary>
    /// Dates each due reminder by when it became the preparer's work: the later of its preparation
    /// date, when its target was recorded and when the preparer was assigned as the person's HR.
    /// </summary>
    private async Task<Dictionary<Guid, DateTimeOffset>> PreparationActionableAtAsync(
        Guid user,
        PerformanceReviewScheduleEntry[] due,
        CancellationToken cancellationToken
    )
    {
        if (due.Length == 0)
            return [];

        var ids = due.Select(x => x.Person.PersonId).ToArray();
        var assignedAt = await responsibilities.ListResponsibilityAssignedAtAsync(
            user,
            ids,
            cancellationToken
        );
        var firstTargetSetAt = await audit.LatestChangesAsync(
            "first-review-target",
            "review.first-target-changed",
            ids,
            cancellationToken
        );
        var closedAt = await db
            .PerformanceReviews.IgnoreAutoIncludes()
            .AsNoTracking()
            .Where(x =>
                ids.Contains(x.PersonId)
                && x.State == PerformanceReviewState.Closed
                && x.ClosedAt != null
            )
            .GroupBy(x => x.PersonId)
            .Select(group => new
            {
                PersonId = group.Key,
                ClosedAt = group.Max(x => x.ClosedAt)!.Value,
            })
            .ToDictionaryAsync(x => x.PersonId, x => x.ClosedAt, cancellationToken);

        // A missing record yields DateTimeOffset.MinValue, which never moves the date.
        return due.ToDictionary(
            x => x.Person.PersonId,
            x =>
            {
                var id = x.Person.PersonId;
                var preparationDue = new DateTimeOffset(
                    x.PrepareOn!.Value.ToDateTime(TimeOnly.MinValue),
                    TimeSpan.Zero
                );
                // The latest approved closure anchors the target; the first target applies before one.
                var targetRecordedAt = x.LastClosedOn is null
                    ? firstTargetSetAt.GetValueOrDefault(id)
                    : closedAt.GetValueOrDefault(id);
                return new[]
                {
                    preparationDue,
                    targetRecordedAt,
                    assignedAt.GetValueOrDefault(id),
                }.Max();
            }
        );
    }

    private async Task<IReadOnlyList<PerformanceReviewScheduleEntry>> AssignedScheduleAsync(
        Guid user,
        ReviewRecurrenceSettings settings,
        CancellationToken cancellationToken
    )
    {
        var subjects = await AssignedReviewPeopleAsync(user, cancellationToken);
        var rows = await ScheduleEntriesAsync(subjects, settings, cancellationToken);
        return rows.OrderBy(x => x.TargetOn is null)
            .ThenBy(x => x.TargetOn)
            .ThenBy(x => x.Person.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.Person.PersonId)
            .ToArray();
    }

    private async Task<PersonnelDirectoryEntry[]> AssignedReviewPeopleAsync(
        Guid user,
        CancellationToken cancellationToken
    )
    {
        var assigned = (
            await responsibilities.ListResponsiblePersonIdsAsync(user, cancellationToken)
        ).ToHashSet();
        if (assigned.Count == 0)
            return [];

        var directory = await people.ListAsync(cancellationToken);
        return directory
            .Where(x => x.IsAvailable && x.UserId != user && assigned.Contains(x.Id))
            .ToArray();
    }

    // Resolves the route value as the person's slug, or as their opaque ID for links that must not carry a slug.
    private async Task<PersonnelDirectoryEntry> ScheduledPersonAsync(
        string personSlug,
        Guid user,
        CancellationToken cancellationToken
    )
    {
        var isId = Guid.TryParse(personSlug, out var personId);
        var person = (await people.ListAsync(cancellationToken)).SingleOrDefault(x =>
            (x.Slug == personSlug || isId && x.Id == personId) && x.IsAvailable && x.UserId != user
        );
        if (
            person is null
            || !await responsibilities.IsResponsibleHrAsync(person.Id, user, cancellationToken)
        )
            throw new GrowthNotFoundException();

        return person;
    }

    private async Task<ReviewRecurrenceSettings> ReadRecurrenceSettingsAsync(
        CancellationToken cancellationToken
    ) =>
        await db.ReviewRecurrenceSettings.AsNoTracking().SingleOrDefaultAsync(cancellationToken)
        ?? new(db.RequiredOrganization);

    private static PerformanceReviewRecurrenceSettings RecurrenceSettings(
        ReviewRecurrenceSettings row
    ) =>
        new(
            row.Enabled,
            row.IntervalMonths,
            row.PreparationLeadMonths,
            row.Version,
            row.CareerLevels
        );

    // Serializes schedule changes, draft creation and initiation for the employee in Growth.
    private Task<int> LockReviewPersonAsync(Guid personId, CancellationToken cancellationToken)
    {
        var key = $"{db.RequiredOrganization:D}:{personId:D}";
        return db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))",
            cancellationToken
        );
    }
}

/// <summary>A due preparation Inbox item and when it became actionable for the preparer.</summary>
internal sealed record PreparationReminder(GrowthInboxItem Item, DateTimeOffset ActionableAt);
