using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Growth.Mentoring;

/// <summary>Projects saved assignment identities against live Personnel links after caller admission.</summary>
internal sealed class ParticipantDirectory(GrowthDbContext db, IPersonnelDirectory people)
{
    internal async Task<RoadmapParticipantSet> GetAsync(
        PersonnelDirectoryEntry subject,
        CancellationToken cancellationToken
    )
    {
        var set = await db
            .RoadmapParticipantSets.AsNoTracking()
            .SingleOrDefaultAsync(x => x.PersonId == subject.Id, cancellationToken);
        return Project(subject, set, await people.ListAsync(cancellationToken));
    }

    internal static RoadmapParticipantSet Project(
        PersonnelDirectoryEntry subject,
        RoadmapParticipants? set,
        IReadOnlyList<PersonnelDirectoryEntry> directory
    ) =>
        new(
            subject.Slug,
            subject.DisplayName,
            set?.Version ?? 0,
            (set?.Participants ?? [])
                .Select(row =>
                {
                    var person = directory.SingleOrDefault(x => x.Id == row.ParticipantPersonId);
                    var available = person is { IsAvailable: true } && person.UserId == row.UserId;
                    return new RoadmapParticipant(
                        row.UserId,
                        row.ParticipantPersonId,
                        person?.DisplayName ?? row.DisplayName,
                        row.Kind,
                        available
                    );
                })
                .OrderBy(x => x.Kind)
                .ThenBy(x => x.DisplayName, StringComparer.Ordinal)
                .ThenBy(x => x.UserId)
                .ToArray()
        );
}
