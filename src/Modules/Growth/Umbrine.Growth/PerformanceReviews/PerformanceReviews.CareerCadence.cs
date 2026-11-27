using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    public async Task<PerformanceReviewScheduleEntry> ChooseCadenceAssignmentAsync(
        string personSlug,
        ChooseReviewCadenceAssignment request,
        CancellationToken cancellationToken
    )
    {
        var (user, _) = await RequireReviewPreparerAsync(cancellationToken);
        var person = await ScheduledPersonAsync(personSlug, user, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockReviewPersonAsync(person.Id, cancellationToken);
        var settings = await ReadRecurrenceSettingsAsync(cancellationToken);
        var entry = (await ScheduleEntriesAsync([person], settings, cancellationToken)).Single();
        if (request.AssignmentId is { } id && !entry.CadenceAssignments.Any(x => x.Id == id))
            throw new GrowthValidationException("growth.review-recurrence.assignment-unavailable");

        var existing = await db.ReviewCadenceChoices.SingleOrDefaultAsync(
            x => x.PersonId == person.Id,
            cancellationToken
        );
        var choice = existing ?? new ReviewCadenceChoice(db.RequiredOrganization, person.Id);
        choice.Choose(request.AssignmentId, request.ExpectedVersion);
        if (existing is null)
            db.ReviewCadenceChoices.Add(choice);

        audit.Stage(
            "review-cadence-assignment",
            person.Id,
            choice.Version,
            "review.cadence-assignment-changed",
            new { choice.AssignmentId }
        );
        await db.SaveChangesAsync(cancellationToken);
        var updated = (await ScheduleEntriesAsync([person], settings, cancellationToken)).Single();
        await transaction.CommitAsync(cancellationToken);
        return updated;
    }

    private sealed record ResolvedCadence(
        ReviewRecurrencePolicy Policy,
        string? CareerLevel,
        bool RequiresChoice,
        ReviewCadenceAssignment[] Assignments,
        Guid? SelectedId
    );

    private static ResolvedCadence ResolveCadence(
        ReviewRecurrencePolicy defaultPolicy,
        Dictionary<string, CareerLevelReviewCadence> rules,
        IReadOnlyList<PersonJobProfileAssignment> assignments,
        Guid? selectedId
    )
    {
        var choices = assignments
            .Where(x => !string.IsNullOrWhiteSpace(x.CareerLevel))
            .Select(x => new ReviewCadenceAssignment(x.Id, x.Profile.Name, x.CareerLevel.Trim()))
            .ToArray();
        var selected = choices.SingleOrDefault(x => x.Id == selectedId);
        var requiresChoice =
            selected is null
            && choices
                .Select(x => x.CareerLevel)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Skip(1)
                .Any();
        if (requiresChoice)
            return new(ReviewRecurrencePolicy.Suggested, null, true, choices, null);

        var level = (selected ?? choices.FirstOrDefault())?.CareerLevel;
        var policy =
            level is not null && rules.TryGetValue(level, out var overrideRule)
                ? new ReviewRecurrencePolicy(
                    overrideRule.Enabled,
                    overrideRule.IntervalMonths,
                    overrideRule.PreparationLeadMonths
                )
                : defaultPolicy;
        return new(policy, level, false, choices, selected?.Id);
    }
}
