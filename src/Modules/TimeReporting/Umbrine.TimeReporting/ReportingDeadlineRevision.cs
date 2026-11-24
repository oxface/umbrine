using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed record ReportingDeadlineRevision(DateOnly EffectiveOn, ReportingDeadlines Rules);
