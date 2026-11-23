using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.Assignments;

internal sealed class Assignment
{
    private Assignment() { }

    public Guid OrganizationId { get; private init; }
    public Guid Id { get; private init; }
    public Guid ProjectId { get; private init; }
    public Guid PersonId { get; private init; }
    public string Responsibility { get; private init; } = "";
    public AssignmentPeriod Period { get; private set; } = null!;

    internal static Assignment Create(
        Guid organizationId,
        Guid id,
        Guid projectId,
        Guid personId,
        AssignmentPeriod period,
        string? responsibility
    ) =>
        new()
        {
            OrganizationId = organizationId,
            Id = id,
            ProjectId = projectId,
            PersonId = personId,
            Responsibility = ProjectLabels.Require(
                responsibility,
                "projects.assignment.responsibility-invalid"
            ),
            Period = period,
        };

    internal bool End(DateOnly endsOn)
    {
        var period = AssignmentPeriod.Create(Period.StartsOn, endsOn);
        if (Period == period)
            return false;
        if (Period.EndsOn is not null)
            throw new ProjectConflictException();

        Period = period;
        return true;
    }
}
