using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Growth.Mentoring;

internal sealed class OffboardingMentoringHandover(GrowthDbContext db)
    : IOffboardingMentoringHandover
{
    public async Task<IReadOnlyList<Guid>> ListMenteeIdsAsync(
        Guid mentorPersonId,
        CancellationToken cancellationToken
    ) =>
        await db
            .RoadmapParticipants.Where(row =>
                row.ParticipantPersonId == mentorPersonId
                && row.Kind == RoadmapParticipantKind.Mentor
            )
            .Select(row => row.PersonId)
            .Distinct()
            .ToArrayAsync(cancellationToken);
}
