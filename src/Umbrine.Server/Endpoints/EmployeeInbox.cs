using System.Text.Json.Serialization;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;

namespace Umbrine.Server.Endpoints;

[JsonConverter(typeof(JsonStringEnumConverter<EmployeeInboxAction>))]
internal enum EmployeeInboxAction
{
    ReviewAgreement = 1,
    ReviewClaim = 2,
    ReviseClaim = 3,
    AssessPerformance = 4,
    ApproveLeave = 5,
    RespondToLeaveCoverage = 6,
    CompleteOnboardingActivity = 7,
    CompleteOffboardingActivity = 8,
    AnswerExpertRequest = 9,
    ReviewObjectiveCancellation = 10,
    PreparePerformanceReview = 11,
}

internal sealed record LeaveInboxSummary(DateOnly StartOn, DateOnly? EndOn);

internal sealed record ExpertInboxSummary(DateOnly StartsOn, DateOnly EndsOn);

internal sealed record EmployeeInboxItem(
    Guid Id,
    EmployeeInboxAction Action,
    string Title,
    string DisplayName,
    string? ObjectiveSlug,
    AssessmentInboxSummary? Assessment,
    LeaveInboxSummary? Leave,
    ChecklistInboxItem? Onboarding = null,
    ChecklistInboxItem? Offboarding = null,
    ExpertInboxSummary? Expert = null,
    ReviewPreparationInboxSummary? Preparation = null
);

internal static class EmployeeInbox
{
    internal static async Task<PagedResult<EmployeeInboxItem>> ListAsync(
        PageRequest page,
        IMyGrowthInbox growth,
        ILeaveInbox leave,
        IOnboardingInbox onboarding,
        IOffboardingInbox offboarding,
        IExpertInvitations experts,
        CancellationToken cancellationToken
    )
    {
        var offset = page.Offset;
        var leaves = await leave.ListAsync(cancellationToken);
        var activities = await onboarding.ListAsync(cancellationToken);
        var departures = await offboarding.ListAsync(cancellationToken);
        var invitations = await experts.ListPendingAsync(cancellationToken);
        var precedingCount = leaves.Count + activities.Count + departures.Count + invitations.Count;
        var items = leaves
            .Select(ProjectLeave)
            .Concat(activities.Select(ProjectOnboarding))
            .Concat(departures.Select(ProjectOffboarding))
            .Concat(invitations.Select(ProjectExpert))
            .Skip(offset)
            .Take(page.PageSize)
            .ToList();

        // Growth keeps its own ordering after the other tasks.
        var growthOffset = Math.Max(0, offset - precedingCount);
        var growthPageIndex = growthOffset / page.PageSize;
        var growthSkip = growthOffset % page.PageSize;
        var current = await growth.ListAsync(
            new(growthPageIndex, page.PageSize),
            cancellationToken
        );
        items.AddRange(
            current.Items.Skip(growthSkip).Take(page.PageSize - items.Count).Select(ProjectGrowth)
        );

        if (
            items.Count < page.PageSize
            && growthSkip != 0
            && (growthPageIndex + 1) * page.PageSize < current.TotalCount
        )
        {
            // The global page starts partway into a Growth page and may cross its end.
            var next = await growth.ListAsync(
                new(growthPageIndex + 1, page.PageSize),
                cancellationToken
            );
            items.AddRange(next.Items.Take(page.PageSize - items.Count).Select(ProjectGrowth));
        }

        return new(items, page.PageIndex, page.PageSize, precedingCount + current.TotalCount);
    }

    private static EmployeeInboxItem ProjectLeave(LeaveInboxItem item) =>
        new(
            item.AbsenceId,
            item.Action == LeaveInboxAction.ApproveLeave
                ? EmployeeInboxAction.ApproveLeave
                : EmployeeInboxAction.RespondToLeaveCoverage,
            "",
            item.PersonName,
            null,
            null,
            new(item.StartOn, item.EndOn),
            null
        );

    private static EmployeeInboxItem ProjectExpert(ExpertInboxItem item) =>
        new(
            item.Id,
            EmployeeInboxAction.AnswerExpertRequest,
            item.Title,
            item.RequestedBy,
            null,
            null,
            null,
            Expert: new(item.StartsOn, item.EndsOn)
        );

    private static EmployeeInboxItem ProjectOnboarding(ChecklistInboxItem item) =>
        new(
            item.ActivityId,
            EmployeeInboxAction.CompleteOnboardingActivity,
            item.Title,
            item.PersonName,
            null,
            null,
            null,
            item
        );

    private static EmployeeInboxItem ProjectOffboarding(ChecklistInboxItem item) =>
        new(
            item.ActivityId,
            EmployeeInboxAction.CompleteOffboardingActivity,
            item.Title,
            item.PersonName,
            null,
            null,
            null,
            Offboarding: item
        );

    private static EmployeeInboxItem ProjectGrowth(GrowthInboxItem item) =>
        new(
            item.Id,
            item.Action switch
            {
                GrowthInboxAction.ReviewAgreement => EmployeeInboxAction.ReviewAgreement,
                GrowthInboxAction.ReviewClaim => EmployeeInboxAction.ReviewClaim,
                GrowthInboxAction.ReviseClaim => EmployeeInboxAction.ReviseClaim,
                GrowthInboxAction.ReviewObjectiveCancellation =>
                    EmployeeInboxAction.ReviewObjectiveCancellation,
                GrowthInboxAction.AssessPerformance => EmployeeInboxAction.AssessPerformance,
                GrowthInboxAction.PreparePerformanceReview =>
                    EmployeeInboxAction.PreparePerformanceReview,
                _ => throw new ArgumentOutOfRangeException(nameof(item)),
            },
            item.Title,
            item.DisplayName,
            item.ObjectiveSlug,
            item.Assessment,
            null,
            Preparation: item.Preparation
        );
}
