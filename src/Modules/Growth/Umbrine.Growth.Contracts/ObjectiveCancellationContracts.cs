using System.Text.Json.Serialization;

namespace Umbrine.Growth.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<ObjectiveCancellationOutcome>))]
public enum ObjectiveCancellationOutcome
{
    Confirmed = 1,
    Declined = 2,
    Withdrawn = 3,
}

public sealed record ObjectiveCancellationRequest(
    Guid Id,
    string Reason,
    ObjectiveReviewActor RequestedBy,
    DateTimeOffset RequestedAt
);

public sealed record ObjectiveCancellationDecision(
    Guid RequestId,
    ObjectiveCancellationOutcome Outcome,
    string Explanation,
    ObjectiveReviewActor DecidedBy,
    DateTimeOffset DecidedAt
);

public sealed record RequestObjectiveCancellation(
    string Reason,
    long ExpectedVersion,
    long ExpectedObjectiveVersion
);

public sealed record WithdrawObjectiveCancellation(Guid RequestId, long ExpectedVersion);

public sealed record DecideObjectiveCancellation(
    Guid RequestId,
    bool IsConfirmed,
    string Explanation,
    long ExpectedVersion,
    long ExpectedAssignmentVersion
);
