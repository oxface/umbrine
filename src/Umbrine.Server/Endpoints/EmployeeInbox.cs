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
    AnswerExpertRequest = 7,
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
    ExpertInboxSummary? Expert
);

internal static class EmployeeInbox
{
    internal static async Task<PagedResult<EmployeeInboxItem>> ListAsync(
        PageRequest page,
        IMyGrowthInbox growth,
        ILeaveInbox leave,
        IExpertInvitations experts,
        CancellationToken cancellationToken
    )
    {
        var offset = page.Offset;
        var leaves = await leave.ListAsync(cancellationToken);
        var invitations = await experts.ListPendingAsync(cancellationToken);
        var first = leaves.Select(ProjectLeave).Concat(invitations.Select(ProjectExpert)).ToArray();
        var items = first.Skip(offset).Take(page.PageSize).ToList();

        // Leave and expert invitations precede the existing Growth order.
        var growthOffset = Math.Max(0, offset - first.Length);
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

        return new(items, page.PageIndex, page.PageSize, first.Length + current.TotalCount);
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
            new(item.StartsOn, item.EndsOn)
        );

    private static EmployeeInboxItem ProjectGrowth(GrowthInboxItem item) =>
        new(
            item.Id,
            item.Action switch
            {
                GrowthInboxAction.ReviewAgreement => EmployeeInboxAction.ReviewAgreement,
                GrowthInboxAction.ReviewClaim => EmployeeInboxAction.ReviewClaim,
                GrowthInboxAction.ReviseClaim => EmployeeInboxAction.ReviseClaim,
                GrowthInboxAction.AssessPerformance => EmployeeInboxAction.AssessPerformance,
                _ => throw new ArgumentOutOfRangeException(nameof(item)),
            },
            item.Title,
            item.DisplayName,
            item.ObjectiveSlug,
            item.Assessment,
            null,
            null
        );
}
