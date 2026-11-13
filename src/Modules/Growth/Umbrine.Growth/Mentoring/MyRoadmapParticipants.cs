using Umbrine.Growth.Contracts;
using Umbrine.Growth.Roadmaps;

namespace Umbrine.Growth.Mentoring;

internal sealed class MyRoadmapParticipants(
    RoadmapAuthorization authorization,
    ParticipantDirectory participants
) : IMyRoadmapParticipants
{
    public async Task<RoadmapParticipantSet> GetAsync(CancellationToken cancellationToken) =>
        await participants.GetAsync(
            await authorization.RequireSelfAsync(cancellationToken),
            cancellationToken
        );
}
