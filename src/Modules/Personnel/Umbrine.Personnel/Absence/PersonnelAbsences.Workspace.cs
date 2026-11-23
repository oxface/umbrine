using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Absence;

internal sealed partial class PersonnelAbsences
{
    public async Task<LeaveWorkspace> GetWorkspaceAsync(CancellationToken cancellationToken)
    {
        var grants = await permissions.ListMineAsync(cancellationToken);
        var userId = UserId;
        var person = await FindLinkedPersonAsync(cancellationToken);
        var own = person is null ? [] : await ListForPersonAsync(person.Id, cancellationToken);
        var assigned = await ListAssignedLeaveAsync(
            userId,
            grants.Contains(AbsencePermissions.Approve),
            cancellationToken
        );

        var participants = await GetParticipantsAsync(
            own.Concat(assigned.Select(item => item.Absence)),
            cancellationToken
        );
        var today = await GetTodayAsync(cancellationToken);

        return new(person?.Slug, today, own, assigned, participants);
    }

    private async Task<LeaveParticipant[]> GetParticipantsAsync(
        IEnumerable<AbsenceDetail> absences,
        CancellationToken cancellationToken
    )
    {
        var participantIds = new HashSet<Guid>();
        foreach (var absence in absences)
        {
            participantIds.UnionWith(absence.ApproverUserIds);
            if (absence.CoveringUserId is { } coverer)
                participantIds.Add(coverer);
        }

        return participantIds.Count == 0
            ? []
            : (await members.ListActiveAsync(cancellationToken))
                .Where(member => participantIds.Contains(member.UserId))
                .Select(member => new LeaveParticipant(member.UserId, member.DisplayName))
                .ToArray();
    }

    public async Task<LeaveRequestOptions> GetRequestOptionsAsync(
        CancellationToken cancellationToken
    )
    {
        await permissions.ListMineAsync(cancellationToken);
        if (await FindLinkedPersonAsync(cancellationToken) is null)
            throw new AbsenceNotFoundException();

        var userId = UserId;
        var coverers = (await members.ListActiveAsync(cancellationToken))
            .Where(member => member.UserId != userId)
            .Select(member => new LeaveParticipant(member.UserId, member.DisplayName))
            .ToArray();
        var eligible = (
            await readiness.ListReadyAsync(AbsencePermissions.Approve, cancellationToken)
        ).ToHashSet();

        return new(coverers.Where(member => eligible.Contains(member.UserId)).ToArray(), coverers);
    }

    private async Task<AssignedLeave[]> ListAssignedLeaveAsync(
        Guid userId,
        bool canApprove,
        CancellationToken cancellationToken,
        Guid? absenceId = null
    )
    {
        var rows = await (
            from row in db.Absences.AsNoTracking()
            join person in db.People.AsNoTracking()
                on new { row.OrganizationId, Id = row.PersonId } equals new
                {
                    person.OrganizationId,
                    person.Id,
                }
            let approval = canApprove
                && EF.Property<Guid[]>(row, "ApproverUserIds").Contains(userId)
                && !EF.Property<Guid[]>(row, "ApprovedUserIds").Contains(userId)
            let coverage = row.CoveringUserId == userId && row.CoverageDecision == null
            where
                (absenceId == null || row.Id == absenceId)
                && row.Status == AbsenceStatus.Pending
                && row.Kind == AbsenceKind.Leave
                && person.RecordedProfile != null
                && (approval || coverage)
            orderby row.Period.StartOn, row.Id
            select new
            {
                Row = row,
                Name = person.RecordedProfile!.DisplayName,
                approval,
                coverage,
            }
        ).ToArrayAsync(cancellationToken);

        return rows.Select(item => new AssignedLeave(
                ToDetail(item.Row),
                item.Name,
                item.approval,
                item.coverage
            ))
            .ToArray();
    }

    private Task<LinkedPerson?> FindLinkedPersonAsync(CancellationToken cancellationToken) =>
        db
            .People.AsNoTracking()
            .Where(person => person.LinkedUserId == UserId && person.RecordedProfile != null)
            .Select(person => new LinkedPerson(person.Id, person.Slug))
            .SingleOrDefaultAsync(cancellationToken);

    private async Task<DateOnly> GetTodayAsync(CancellationToken cancellationToken)
    {
        var calendar = await organizations.GetWorkingCalendarAsync(cancellationToken);
        return DateOnly.FromDateTime(
            TimeZoneInfo
                .ConvertTimeBySystemTimeZoneId(clock.GetUtcNow(), calendar.TimeZoneId)
                .DateTime
        );
    }

    private sealed record LinkedPerson(Guid Id, string Slug);
}
