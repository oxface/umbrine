using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Server.Endpoints;

internal sealed record EmployeeNotification(
    GrowthNotification? Growth = null,
    LeaveNotification? Leave = null,
    ProbationNotification? Probation = null
);

internal static class EmployeeNotifications
{
    internal static async Task<PagedResult<EmployeeNotification>> ListAsync(
        PageRequest page,
        IMyGrowthNotifications growth,
        IMyLeaveNotifications leave,
        IMyProbationNotifications probation,
        CancellationToken cancellationToken
    )
    {
        var offset = page.Offset;
        var growthItems = await growth.ListCurrentAsync(cancellationToken);
        var leaveItems = await leave.ListCurrentAsync(cancellationToken);
        var probationItems = await probation.ListCurrentAsync(cancellationToken);

        var items = growthItems
            .Select(item => new EmployeeNotification(Growth: item))
            .Concat(leaveItems.Select(item => new EmployeeNotification(Leave: item)))
            .Concat(probationItems.Select(item => new EmployeeNotification(Probation: item)))
            .OrderByDescending(item =>
                item.Growth?.ActivityAt ?? item.Leave?.ActivityAt ?? item.Probation?.ActivityAt
            )
            .ThenBy(item =>
                item.Growth?.Key.SubjectId
                ?? item.Leave?.Key.AbsenceId
                ?? item.Probation!.Key.CaseId
            )
            .ThenBy(item => item.Growth is null)
            .ThenBy(item => item.Leave is null)
            .ThenBy(item =>
                (int?)item.Growth?.Key.Kind
                ?? (int?)item.Leave?.Key.Kind
                ?? (int)item.Probation!.Key.Kind
            )
            .ThenBy(item => item.Probation?.Key.Occurrence)
            .Skip(offset)
            .Take(page.PageSize)
            .ToArray();

        return new(
            items,
            page.PageIndex,
            page.PageSize,
            growthItems.Count + leaveItems.Count + probationItems.Count
        );
    }
}
