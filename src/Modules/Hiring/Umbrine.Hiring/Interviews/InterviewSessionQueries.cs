using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Interviews;

internal static class InterviewSessionQueries
{
    internal static IQueryable<InterviewSession> Visible(
        HiringDbContext db,
        Guid userId,
        Guid[] linkedPersonIds
    ) =>
        db.InterviewSessions.Where(x =>
            x.OwnerId == userId
            || x.Participants.Any(p =>
                p.SharedUserId == userId && linkedPersonIds.Contains(p.PersonId)
            )
        );
}
