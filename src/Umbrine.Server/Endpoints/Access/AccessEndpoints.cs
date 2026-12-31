using Umbrine.Access;

namespace Umbrine.Server.Endpoints.Access;

internal static class AccessEndpoints
{
    internal static IServiceCollection AddAccessHttp(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddExceptionHandler<AccessExceptionHandler>();
        services.AddOptions<AccessWriteLimits>().BindConfiguration("Access:WriteLimits");
        services
            .AddOptions<WorkingCalendarLimits>()
            .BindConfiguration("Access:WorkingCalendarLimits");
        return services.AddAccessModule(connectionString);
    }

    internal static RouteGroupBuilder MapAccessEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api")
            .RequireAuthorization()
            .ProducesProblem(401)
            .ProducesProblem(403)
            .ProducesProblem(500);

        AccountEndpoints.Map(app, api);
        var organization = OrganizationEndpoints.Map(api);
        MembershipEndpoints.Map(organization);
        BusinessGrantEndpoints.Map(organization);
        BusinessRoleEndpoints.Map(organization);
        InvitationEndpoints.Map(api, organization);
        return organization;
    }
}
