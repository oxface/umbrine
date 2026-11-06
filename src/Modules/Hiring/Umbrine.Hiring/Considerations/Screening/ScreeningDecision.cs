using Umbrine.Hiring.Contracts.Considerations.Screening;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.Considerations.Screening;

internal sealed class ScreeningDecision
{
    public ScreeningOutcome Outcome { get; private set; }
    public string Reason { get; private set; } = "";
    public Guid DecidedBy { get; private set; }
    public DateTimeOffset DecidedAt { get; private set; }
    public long ConsiderationVersion { get; private set; }
    public string BasisVersion { get; private set; } = "";
    public string BriefSourceVersion { get; private set; } = "";
    public bool WasBriefStale { get; private set; }

    internal static ScreeningDecision Create(
        RecordScreeningDecision request,
        Guid actor,
        DateTimeOffset at,
        string briefSourceVersion,
        bool wasBriefStale,
        ScreeningDecision? previous
    )
    {
        if (
            !Enum.IsDefined(request.Outcome)
            || request.Reason is null
            || request.Reason.Length > 8000
            || actor == Guid.Empty
            || string.IsNullOrWhiteSpace(request.ExpectedBasisVersion)
            || request.ExpectedBasisVersion.Length != 64
        )
            throw new HiringValidationException("hiring.screening.invalid");
        if (
            (request.Outcome == ScreeningOutcome.Reject || previous is not null)
            && string.IsNullOrWhiteSpace(request.Reason)
        )
            throw new HiringValidationException("hiring.screening.reason-required");

        return new()
        {
            Outcome = request.Outcome,
            Reason = request.Reason.Trim(),
            DecidedBy = actor,
            DecidedAt = at,
            ConsiderationVersion = request.ExpectedVersion,
            BasisVersion = request.ExpectedBasisVersion,
            BriefSourceVersion = briefSourceVersion,
            WasBriefStale = wasBriefStale,
        };
    }
}
