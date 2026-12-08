using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

/// <summary>Deadline rules effective from a reporting date, and when they were saved.</summary>
/// <remarks>The recorded time dates reminders for periods these rules govern.</remarks>
internal sealed record ReportingDeadlineRevision(
    DateOnly EffectiveOn,
    ReportingDeadlines Rules,
    DateTimeOffset RecordedAt
);
