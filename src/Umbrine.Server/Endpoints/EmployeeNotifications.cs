using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Server.Endpoints;

internal sealed record EmployeeNotification(GrowthNotification? Growth, LeaveNotification? Leave);

internal static class EmployeeNotifications
{
    internal static async Task<PagedResult<EmployeeNotification>> ListAsync(
        PageRequest page,
        IMyGrowthNotifications growth,
        IMyLeaveNotifications leave,
        CancellationToken cancellationToken
    )
    {
        var offset = page.Offset;
        var growthItems = await growth.ListCurrentAsync(cancellationToken);
        var leaveItems = await leave.ListCurrentAsync(cancellationToken);

        var items = growthItems
            .Select(item => new EmployeeNotification(item, null))
            .Concat(leaveItems.Select(item => new EmployeeNotification(null, item)))
            .OrderByDescending(item => item.Growth?.ActivityAt ?? item.Leave?.ActivityAt)
            .ThenBy(item => item.Growth?.Key.SubjectId ?? item.Leave!.Key.AbsenceId)
            .ThenBy(item => item.Growth is null)
            .ThenBy(item =>
                item.Growth is { } growthItem ? (int)growthItem.Key.Kind : (int)item.Leave!.Key.Kind
            )
            .Skip(offset)
            .Take(page.PageSize)
            .ToArray();

        return new(items, page.PageIndex, page.PageSize, growthItems.Count + leaveItems.Count);
    }
}
