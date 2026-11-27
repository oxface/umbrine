using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;

namespace Umbrine.Server.Endpoints;

internal static class EmployeeEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        EmployeeTechnologyEndpoints.Map(organization);
        EmployeeNotificationEndpoints.Map(organization);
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
                    IExpertInvitations experts,
                    CancellationToken cancellationToken
                ) =>
                    EmployeeInbox.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        growth,
                        leave,
                        onboarding,
                        offboarding,
                        experts,
                        cancellationToken
                    )
            )
            .WithTags("Employee")
            .WithName("ListMyEmployeeInbox");
    }
}
