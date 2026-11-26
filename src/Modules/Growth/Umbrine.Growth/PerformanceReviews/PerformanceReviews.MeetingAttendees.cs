using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    public async Task<ReviewMeetingAttendees> MeetingAttendeesAsync(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var row = await RequiredAsync(id, cancellationToken);
        if (!(await AdmitAsync(row, cancellationToken)).Prepare)
            throw new AccessDeniedException();

        return await ReadMeetingAttendeesAsync(row, cancellationToken);
    }

    public async Task<ReviewMeetingAttendees> ChangeMeetingAttendeesAsync(
        Guid id,
        ChangeReviewMeetingAttendees request,
        CancellationToken cancellationToken
    )
    {
        if (request.UserIds is null || request.UserIds.Count > 100)
            throw new GrowthValidationException("growth.review.meeting-attendees-invalid");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockAsync(id, cancellationToken);
        if (!(await AdmitAsync(row, cancellationToken)).Prepare)
            throw new AccessDeniedException();

        var roster = await ReadMeetingAttendeesAsync(row, cancellationToken);
        var eligible = roster.Candidates.Select(person => person.UserId).ToHashSet();
        var attendeeIds = request.UserIds.Distinct().Order().ToArray();
        if (attendeeIds.Any(userId => !eligible.Contains(userId)))
            throw new GrowthValidationException("growth.review.meeting-attendees-invalid");

        var before = row.MeetingAttendeeUserIds;
        if (row.ChangeMeetingAttendees(attendeeIds, request.ExpectedVersion))
        {
            audit.Stage(
                "performance-review-meeting-attendees",
                id,
                row.MeetingAttendanceVersion,
                "review.meeting-attendees-changed",
                new { Before = before, After = attendeeIds }
            );
            await db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        var attendees = roster
            .Candidates.Where(person => attendeeIds.Contains(person.UserId))
            .ToArray();
        return roster with { Version = row.MeetingAttendanceVersion, Attendees = attendees };
    }

    private async Task<ReviewMeetingAttendees> ReadMeetingAttendeesAsync(
        PerformanceReview row,
        CancellationToken cancellationToken
    )
    {
        var subject = (await people.ListAsync(cancellationToken)).SingleOrDefault(person =>
            person.Id == row.PersonId
        );
        var candidates = (await members.ListActiveAsync(cancellationToken))
            .Where(member => member.UserId != subject?.UserId)
            .OrderBy(member => member.DisplayName)
            .ThenBy(member => member.UserId)
            .Select(member => new ReviewPerson(member.UserId, member.DisplayName))
            .ToArray();
        var byId = candidates.ToDictionary(person => person.UserId);
        var attendees = new List<ReviewPerson>();
        foreach (var userId in row.MeetingAttendeeUserIds)
        {
            if (byId.TryGetValue(userId, out var candidate))
                attendees.Add(candidate);
            else if (await members.FindAsync(userId, cancellationToken) is { } member)
                attendees.Add(new(userId, member.DisplayName));
        }

        return new(
            row.MeetingAttendanceVersion,
            attendees.OrderBy(person => person.Name).ThenBy(person => person.UserId).ToArray(),
            candidates
        );
    }
}
