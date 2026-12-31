namespace Umbrine.TimeReporting;

/// <summary>
/// Bounds on undecided overtime requests. The documented default applies unless a host binds
/// another positive value. There is no per-organization override.
/// </summary>
public sealed class OvertimeRequestLimits
{
    /// <summary>
    /// Pending planned (advance) requests one person can hold at once across all projects; an
    /// approval or refusal frees a slot. Actual and adjustment requests are not counted because
    /// reported excess hours already bound them.
    /// </summary>
    public int MaxPendingAdvancePerPerson { get; set; } = 10;
}
