using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class OpeningEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var openings = organization
            .MapGroup("/hiring/openings")
            .WithTags("Hiring")
            .ProducesProblem(404);
        var writes = openings
            .MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422);
        OpeningReadEndpoints.Map(openings);
        TextFormattingEndpoints.MapOpenings(writes);
        OpeningWriteEndpoints.Map(writes);
        OpeningConversationEndpoints.Map(openings, writes);
        OpeningInterviewerEndpoints.Map(openings, writes);
        OpeningPreparationEndpoints.Map(openings, writes);
        OpeningBlueprintEndpoints.Map(openings, writes);
    }
}
