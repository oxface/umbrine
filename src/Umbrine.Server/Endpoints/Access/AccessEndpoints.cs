namespace Umbrine.Server.Endpoints.Access;

internal static class AccessEndpoints
{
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
