using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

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
                    ILeaveInbox leave,
                    IOnboardingInbox onboarding,
                    IOffboardingInbox offboarding,
                    CancellationToken cancellationToken
                ) =>
                    EmployeeInbox.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        growth,
                        leave,
                        onboarding,
                        offboarding,
                        cancellationToken
                    )
            )
            .WithTags("Employee")
            .WithName("ListMyEmployeeInbox");
    }
}
