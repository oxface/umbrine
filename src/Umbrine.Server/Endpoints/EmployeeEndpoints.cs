using Umbrine.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.Server.Endpoints;

internal static class EmployeeEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        organization
            .MapGet(
                "/employee/inbox",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    IMyGrowthInbox growth,
                    CancellationToken cancellationToken
                ) =>
                    growth.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithTags("Employee")
            .WithName("ListMyEmployeeInbox");
    }
}
