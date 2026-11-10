namespace Umbrine.Hiring.Contracts.Interviews;

public enum InterviewClockStatus
{
    NotStarted = 1,
    Running = 2,
    Paused = 3,
    Finished = 4,
}

public enum InterviewClockAction
{
    Start = 1,
    Pause = 2,
    Finish = 3,
}

public sealed record InterviewTimeSlice(
    string SectionKey,
    string? MaterialSlug,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt
);

public sealed record InterviewTiming(
    InterviewClockStatus Status,
    DateTimeOffset ObservedAt,
    IReadOnlyList<InterviewTimeSlice> Slices
);

public sealed record ChangeInterviewClock(
    long ExpectedVersion,
    InterviewClockAction Action,
    string? SectionKey,
    string? MaterialSlug
);

public sealed record UpdateInterviewReference(long ExpectedVersion, string SharedContext);

/// <summary>Organizer-controlled shared timing and reviewed candidate reference for an existing interview.</summary>
/// <remarks>Requires session management and current case maintenance. All changes check the shared
/// session version and commit audit atomically. Clock changes never submit or expose private notes.
/// While running, organizer navigation selects the timed topic; participant navigation has no shared effect.
/// Finishing without starting supports notes captured after an interview. Continuing after finish appends a new interval without changing earlier timing.</remarks>
public interface IInterviewSessionConduct
{
    Task<InterviewSessionDetail> ChangeClockAsync(
        string slug,
        ChangeInterviewClock request,
        CancellationToken cancellationToken
    );
    Task<InterviewSessionDetail> UpdateReferenceAsync(
        string slug,
        UpdateInterviewReference request,
        CancellationToken cancellationToken
    );
}
