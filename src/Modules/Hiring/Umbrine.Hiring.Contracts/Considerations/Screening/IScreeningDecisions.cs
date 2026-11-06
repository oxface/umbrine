using System.Text.Json.Serialization;

namespace Umbrine.Hiring.Contracts.Considerations.Screening;

[JsonConverter(typeof(JsonStringEnumConverter<ScreeningOutcome>))]
public enum ScreeningOutcome
{
    ProceedToInterview = 1,
    Reject = 2,
}

/// <summary>Attribution and evidence identifiers retained with a human decision.</summary>
/// <remarks>BriefSourceVersion is the saved brief's source fingerprint at the time of decision; empty when no brief was saved.</remarks>
public sealed record ScreeningDecisionDetail(
    ScreeningOutcome Outcome,
    string Reason,
    Guid DecidedBy,
    DateTimeOffset DecidedAt,
    long ConsiderationVersion,
    string BasisVersion,
    string BriefSourceVersion,
    bool WasBriefStale
);

/// <summary>Current outcome and the versions used to review the displayed brief and sources.</summary>
/// <remarks>BasisVersion fingerprints the current sources, saved brief content and stale-brief status.
/// SourceVersion is the current source fingerprint, also returned by the brief read; it differs from the saved brief's older source version.</remarks>
public sealed record ScreeningReview(
    string ConsiderationSlug,
    long Version,
    string BasisVersion,
    string SourceVersion,
    ScreeningDecisionDetail? Decision,
    bool IsBasisChanged,
    bool IsBriefStale,
    bool HasSavedBrief,
    bool IsArchived
);

public sealed record RecordScreeningDecision(
    ScreeningOutcome Outcome,
    string Reason,
    long ExpectedVersion,
    string ExpectedBasisVersion
);

/// <summary>Records human screening outcomes for one accessible Opening consideration.</summary>
/// <remarks>Deciding requires explicit decision authority plus source viewing. Each decision checks the
/// reviewed case/evidence versions and commits its current state and immutable evidence audit together.
/// A later decision replaces only the current outcome, retaining earlier decisions and their evidence.
/// No operation changes the shared candidate, another case, an external ATS or an interview assignment.</remarks>
public interface IScreeningDecisions
{
    Task<ScreeningReview> GetAsync(string considerationSlug, CancellationToken cancellationToken);
    Task<ScreeningReview> RecordAsync(
        string considerationSlug,
        RecordScreeningDecision request,
        CancellationToken cancellationToken
    );
}
