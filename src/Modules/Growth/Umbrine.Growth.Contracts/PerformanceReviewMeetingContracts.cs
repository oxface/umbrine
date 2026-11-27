namespace Umbrine.Growth.Contracts;

public sealed record ReviewMeetingWindow(DateOnly StartsOn, DateOnly EndsOn, int DailyCapacity);

public sealed record PreviewReviewMeetings(
    IReadOnlyList<string> PersonSlugs,
    ReviewMeetingWindow Window
);

public sealed record ReviewMeetingProposal(
    ReviewSubject Person,
    DateOnly? TargetOn,
    DateOnly? ExistingOn,
    DateOnly? SuggestedOn,
    long Version
);

public sealed record ReviewMeetingDay(DateOnly Date, int Booked);

public sealed record ReviewMeetingPreview(
    IReadOnlyList<ReviewMeetingProposal> Meetings,
    IReadOnlyList<ReviewMeetingDay> AvailableDays
);

public sealed record ReviewMeetingPlacement(
    string PersonSlug,
    DateOnly PlannedOn,
    long ExpectedVersion
);

public sealed record SaveReviewMeetings(
    ReviewMeetingWindow Window,
    IReadOnlyList<ReviewMeetingPlacement> Meetings
);

public sealed record ReviewCalendarMeeting(ReviewSubject Person, DateOnly PlannedOn);

public sealed record ReviewMeetingCalendar(
    DateOnly Month,
    DateOnly Today,
    IReadOnlyList<ReviewCalendarMeeting> Meetings
);

/// <summary>Plans review meeting dates within assigned HR's current responsibility.</summary>
public interface IPerformanceReviewMeetings
{
    /// <summary>Lists assigned employees' planned meetings in the selected organization-local month.</summary>
    Task<ReviewMeetingCalendar> CalendarAsync(DateOnly? month, CancellationToken cancellationToken);

    /// <summary>Proposes dates from working days and the caller's remaining capacity.</summary>
    Task<ReviewMeetingPreview> PreviewMeetingsAsync(
        PreviewReviewMeetings request,
        CancellationToken cancellationToken
    );

    /// <summary>Revalidates current authority, versions, calendar and capacity before committing a batch.</summary>
    Task<ReviewMeetingCalendar> SaveMeetingsAsync(
        SaveReviewMeetings request,
        CancellationToken cancellationToken
    );
}
