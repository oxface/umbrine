namespace Umbrine.Projects;

/// <summary>
/// Bounds on pending occasional-work assignment requests. The defaults are the approved v1
/// limits; hosts may bind other positive values. There is no per-organization override.
/// </summary>
public sealed class AssignmentRequestLimits
{
    /// <summary>
    /// How many days after the organization's current date a work date can be requested. Work
    /// dates also cannot precede the requester's earliest open reporting month.
    /// </summary>
    public int MaxDaysAhead { get; set; } = 90;

    /// <summary>Pending requests one person can hold at once; deciding or withdrawing one frees a slot.</summary>
    public int MaxPendingPerPerson { get; set; } = 10;
}
