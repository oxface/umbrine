using System.Text.Json.Serialization;

namespace Umbrine.Personnel.Contracts;

public static class AbsencePermissions
{
    public const string Approve = "personnel.absence.approve";
    public const string Coordinate = "personnel.absence.coordinate";
    public const string ViewAvailability = "personnel.absence.view-availability";
}

[JsonConverter(typeof(JsonStringEnumConverter<AbsenceKind>))]
public enum AbsenceKind
{
    Leave = 1,
    Sickness = 2,
}

[JsonConverter(typeof(JsonStringEnumConverter<AbsenceStatus>))]
public enum AbsenceStatus
{
    Pending = 1,
    Confirmed = 2,
    Reported = 3,
    Rejected = 4,
    Cancelled = 5,
}

[JsonConverter(typeof(JsonStringEnumConverter<AbsenceDecision>))]
public enum AbsenceDecision
{
    Accepted = 1,
    Declined = 2,
}

public sealed record AbsencePeriod(DateOnly StartOn, DateOnly? EndOn, decimal? Hours);

public sealed record RequestLeave(
    AbsencePeriod Period,
    bool IsPaid,
    Guid[] ApproverUserIds,
    Guid CoveringUserId,
    string? Description = null
);

public sealed record ReportSickness(AbsencePeriod Period, bool IsPaid);

public sealed record CorrectSickness(AbsencePeriod Period, bool IsPaid, long ExpectedVersion);

public sealed record DecideAbsence(AbsenceDecision Decision, long ExpectedVersion);

public sealed record DecideLeave(
    AbsenceDecision Decision,
    long ExpectedVersion,
    string? Description = null
);

public sealed record LeaveApprovalDecision(
    Guid UserId,
    AbsenceDecision Decision,
    string? Description,
    DateTimeOffset DecidedAt
);

public sealed record ChangeLeaveCoverer(Guid CoveringUserId, long ExpectedVersion);

public sealed record CancelLeave(long ExpectedVersion);

public sealed record AbsenceDetail(
    Guid Id,
    Guid PersonId,
    AbsenceKind Kind,
    AbsenceStatus Status,
    AbsencePeriod Period,
    bool IsPaid,
    IReadOnlyList<Guid> ApproverUserIds,
    IReadOnlyList<Guid> ApprovedUserIds,
    Guid? CoveringUserId,
    AbsenceDecision? CoverageDecision,
    long Version,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        string? Description = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        IReadOnlyList<LeaveApprovalDecision>? ApprovalDecisions = null
);

public sealed record UnavailablePeriod(DateOnly StartsOn, DateOnly EndsOn, decimal? Hours);

public sealed record PersonUnavailability(Guid PersonId, IReadOnlyList<UnavailablePeriod> Periods);

/// <summary>Records dated leave and sickness in the admitted organization. Both period dates are inclusive.</summary>
public interface IPersonnelAbsences
{
    /// <summary>Lists visible confirmed or reported unavailability without reasons or record details.</summary>
    Task<IReadOnlyList<PersonUnavailability>> ListUnavailabilityAsync(
        Guid[] personIds,
        DateOnly startsOn,
        DateOnly endsOn,
        CancellationToken cancellationToken
    );

    /// <summary>Lists active linked colleagues when the caller has the availability permission.</summary>
    Task<IReadOnlyList<AvailabilityColleague>> ListAvailabilityColleaguesAsync(
        CancellationToken cancellationToken
    );

    /// <summary>Lists date-only availability for an active linked colleague in the requested month.</summary>
    Task<IReadOnlyList<ColleagueAvailabilityPeriod>> ListColleagueAvailabilityAsync(
        Guid personId,
        DateOnly month,
        CancellationToken cancellationToken
    );

    /// <summary>Reads the caller's working calendar or that of an authorized active colleague.</summary>
    Task<PersonnelWorkingCalendar> GetAvailabilityCalendarAsync(
        Guid? colleagueId,
        CancellationToken cancellationToken
    );

    /// <summary>Lists the caller's absences and their pending approval and coverage actions.</summary>
    Task<LeaveWorkspace> GetWorkspaceAsync(CancellationToken cancellationToken);

    /// <summary>Lists eligible approvers and covering colleagues for the caller's linked profile.</summary>
    Task<LeaveRequestOptions> GetRequestOptionsAsync(CancellationToken cancellationToken);

    /// <summary>Suggests eligible managers from the caller's assignments overlapping the requested dates.</summary>
    Task<IReadOnlyList<LeaveApproverSuggestion>> ListApproverSuggestionsAsync(
        DateOnly startOn,
        DateOnly endOn,
        CancellationToken cancellationToken
    );

    /// <summary>Lists records for the linked person or their authorized coordinating HR.</summary>
    Task<IReadOnlyList<AbsenceDetail>> ListAsync(
        string personSlug,
        CancellationToken cancellationToken
    );

    /// <summary>Returns the visible record for its participant or authorized coordinating HR.</summary>
    Task<AbsenceDetail> GetAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Submits planned leave as the linked person, with eligible approvers and a named coverer.</summary>
    Task<AbsenceDetail> RequestLeaveAsync(
        string personSlug,
        RequestLeave request,
        CancellationToken cancellationToken
    );

    /// <summary>Records sickness immediately for the linked caller or their assigned coordinating HR.</summary>
    Task<AbsenceDetail> ReportSicknessAsync(
        string personSlug,
        ReportSickness request,
        CancellationToken cancellationToken
    );

    /// <summary>Corrects a sickness report while preserving its prior state in the business audit.</summary>
    Task<AbsenceDetail> CorrectSicknessAsync(
        Guid id,
        CorrectSickness request,
        CancellationToken cancellationToken
    );

    /// <summary>Records a decision by a named approver with current approval permission.</summary>
    Task<AbsenceDetail> DecideLeaveAsync(
        Guid id,
        DecideLeave request,
        CancellationToken cancellationToken
    );

    /// <summary>Records a decision by the covering colleague.</summary>
    Task<AbsenceDetail> DecideCoverageAsync(
        Guid id,
        DecideAbsence request,
        CancellationToken cancellationToken
    );

    /// <summary>Reassigns declined coverage to a different eligible colleague while leave is pending.</summary>
    Task<AbsenceDetail> ChangeLeaveCovererAsync(
        Guid id,
        ChangeLeaveCoverer request,
        CancellationToken cancellationToken
    );

    /// <summary>Cancels future pending or confirmed leave for its linked person, in the organization time zone.</summary>
    Task<AbsenceDetail> CancelLeaveAsync(
        Guid id,
        CancelLeave request,
        CancellationToken cancellationToken
    );
}

public sealed class AbsenceNotFoundException : Exception;
