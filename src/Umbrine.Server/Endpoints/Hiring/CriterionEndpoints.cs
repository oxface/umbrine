using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class CriterionEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var criteria = organization
            .MapGroup("/hiring/criteria")
            .WithTags("Hiring")
            .ProducesProblem(404);
        var writes = criteria
            .MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422);
        CriterionReadEndpoints.Map(criteria);
        CriterionWriteEndpoints.Map(writes);
        CriterionConversationEndpoints.Map(criteria, writes);
    }
}
