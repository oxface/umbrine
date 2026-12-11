namespace Umbrine.Access;

/// <summary>
/// Size budget for an organization's working calendar. Saves over the budget are refused before
/// holiday validation and persistence, so every calendar reader processes a bounded collection.
/// The defaults fit years of shared and location holidays; hosts may bind other positive values.
/// </summary>
public sealed class WorkingCalendarLimits
{
    /// <summary>Holidays in the shared list or in the list of any one work location.</summary>
    public int HolidaysPerList { get; set; } = 400;

    /// <summary>Holidays across the shared list and every work location together.</summary>
    public int HolidaysPerOrganization { get; set; } = 4000;
}
