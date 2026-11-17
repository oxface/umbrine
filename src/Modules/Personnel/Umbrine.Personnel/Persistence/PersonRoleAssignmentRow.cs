namespace Umbrine.Personnel.Persistence;

internal sealed class PersonRoleAssignmentRow
{
    public Guid OrganizationId { get; set; }
    public Guid PersonId { get; set; }
    public Guid Id { get; set; }
    public int Position { get; set; }
    public string ProfileSlug { get; set; } = "";
    public int ProfileRevision { get; set; }
    public string ProfileName { get; set; } = "";
    public string JobTitle { get; set; } = "";
    public string CareerLevel { get; set; } = "";
    public DateOnly StartsOn { get; set; }
    public DateOnly? EndsOn { get; set; }
}
