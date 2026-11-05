using System.Text.Json.Serialization;

namespace Umbrine.Hiring.Contracts.Considerations.Briefs;

/// <summary>Distinguishes unknown evidence from source-reported mismatches and contradictory sources.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CandidateBriefWarningKind>))]
public enum CandidateBriefWarningKind
{
    MissingEvidence = 1,
    ReportedMismatch = 2,
    ConflictingSources = 3,
}

/// <summary>An advisory issue on its containing criterion, with references to the supplied source fields.</summary>
/// <remarks>Describes a point for human clarification, never assessed proficiency or a progression decision.</remarks>
public sealed record CandidateBriefWarning(
    CandidateBriefWarningKind Kind,
    string Message,
    IReadOnlyList<string> SourceKeys
)
{
    private readonly List<string> sourceKeys = SourceKeys is null ? null! : SourceKeys.ToList();

    private CandidateBriefWarning()
        : this(CandidateBriefWarningKind.MissingEvidence, "", []) { }

    public IReadOnlyList<string> SourceKeys
    {
        get => sourceKeys?.AsReadOnly()!;
        init => sourceKeys = value is null ? null! : value.ToList();
    }
}
