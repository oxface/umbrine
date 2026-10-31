using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel;

internal sealed partial class People
{
    private enum PersonCandidatePurpose
    {
        AccountLink = 1,
        ResponsiblePeoplePartner = 2,
    }

    // Each entry point checks its operation permission first. Relationships are contextual hints,
    // never an alternative to candidate eligibility or authorization at the write boundary.
    private async Task<IReadOnlyList<PersonCandidate>> GetMemberCandidatesAsync(
        PersonCandidatePurpose purpose,
        CancellationToken cancellationToken
    )
    {
        var userId = Guid.Parse(actors.Current.RequireIdentifiedActor().Id!.Value);
        var ownHr =
            await db
                .People.AsNoTracking()
                .Where(x => x.LinkedUserId == userId)
                .Select(x => x.ResponsibleHrUserIds)
                .SingleOrDefaultAsync(cancellationToken)
            ?? [];
        var supported = await db
            .People.AsNoTracking()
            .Where(x => x.ResponsibleHrUserIds.Contains(userId))
            .Select(x => new { x.LinkedUserId, x.ResponsibleHrUserIds })
            .ToArrayAsync(cancellationToken);
        var sharedHr = supported
            .SelectMany(x => x.ResponsibleHrUserIds)
            .Where(x => x != userId)
            .ToHashSet();
        var supportedUsers = supported
            .Where(x => x.LinkedUserId.HasValue)
            .Select(x => x.LinkedUserId!.Value)
            .ToHashSet();
        var directory = await members.ListActiveWithRolesAsync(cancellationToken);
        return directory
            .Select(member =>
            {
                var connections = new List<PersonCandidateRelationship>();
                if (ownHr.Contains(member.UserId))
                    connections.Add(PersonCandidateRelationship.YourResponsibleHr);
                if (sharedHr.Contains(member.UserId))
                    connections.Add(PersonCandidateRelationship.SharedHrResponsibility);
                if (supportedUsers.Contains(member.UserId))
                    connections.Add(PersonCandidateRelationship.YouSupportAsHr);
                return new PersonCandidate(
                    member.UserId,
                    member.DisplayName,
                    member
                        .Roles.Select(role => new PersonCandidateRole(role.Id, role.Name))
                        .ToArray(),
                    connections,
                    purpose == PersonCandidatePurpose.ResponsiblePeoplePartner
                        && (ownHr.Contains(member.UserId) || sharedHr.Contains(member.UserId))
                );
            })
            .OrderByDescending(x => x.IsSuggested)
            .ThenBy(x => x.DisplayName, StringComparer.Ordinal)
            .ThenBy(x => x.UserId)
            .ToArray();
    }
}
