using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class InterviewContentEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var criteria = organization
            .MapGroup("/hiring/interview-content")
            .WithTags("Hiring")
            .ProducesProblem(404);
        var writes = criteria
            .MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422);
        InterviewContentReadEndpoints.Map(criteria);
        InterviewContentWriteEndpoints.Map(writes);
        InterviewContentConversationEndpoints.Map(criteria, writes);
        InterviewContentBatchEndpoints.Map(criteria, writes);
    }
}
