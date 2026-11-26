using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Checklists;

internal sealed class OffboardingHandoverReader(
    PersonnelDbContext db,
    IOffboardingMentoringHandover mentoring,
    IOffboardingProjectHandover projects
)
{
    internal async Task<OffboardingHandover> ReadAsync(
        Guid personId,
        CancellationToken cancellationToken
    )
    {
        var menteeIds = await mentoring.ListMenteeIdsAsync(personId, cancellationToken);
        var mentees =
            menteeIds.Count == 0
                ? []
                : await db
                    .People.Where(person =>
                        menteeIds.Contains(person.Id) && person.RecordedProfile != null
                    )
                    .OrderBy(person => person.RecordedProfile!.DisplayName)
                    .ThenBy(person => person.Id)
                    .Select(person => new OffboardingMentee(
                        person.Id,
                        person.RecordedProfile!.DisplayName
                    ))
                    .ToArrayAsync(cancellationToken);
        var reviews = await projects.ListProjectReviewsAsync(personId, cancellationToken);
        return new(mentees, reviews);
    }
}
