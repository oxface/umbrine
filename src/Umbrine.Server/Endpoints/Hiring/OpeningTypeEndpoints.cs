using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class OpeningTypeEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var types = organization
            .MapGroup("/hiring/opening-types")
            .WithTags("Hiring")
            .ProducesProblem(404);
        var writes = types
            .MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422);
        OpeningTypeReadEndpoints.Map(types);
        OpeningTypeWriteEndpoints.Map(writes);
        OpeningTypeConversationEndpoints.Map(types, writes);
    }
}
