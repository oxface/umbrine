using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.Assignments;

internal sealed class Assignment
{
    private Assignment() { }

    public Guid OrganizationId { get; private init; }
    public Guid Id { get; private init; }
    public Guid ProjectId { get; private init; }
    public Guid PersonId { get; private init; }
    public string Responsibility { get; private set; } = "";
    public string? ImportSourceKey { get; private init; }
    public AssignmentPeriod Period { get; private set; } = null!;

    internal static Assignment Create(
        Guid organizationId,
        Guid id,
        Guid projectId,
        Guid personId,
        AssignmentPeriod period,
        string? responsibility,
        string? importSourceKey = null
    ) =>
        new()
        {
            OrganizationId = organizationId,
            Id = id,
            ImportSourceKey = importSourceKey,
            ProjectId = projectId,
            PersonId = personId,
            Responsibility = ProjectLabels.Require(
                responsibility,
                "projects.assignment.responsibility-invalid"
            ),
            Period = period,
        };

    internal void CorrectImportedDetails(AssignmentPeriod period, string responsibility)
    {
        if (period.StartsOn != Period.StartsOn)
            throw new ProjectValidationException("import.project-assignment-identity-changed");

        Responsibility = ProjectLabels.Require(
            responsibility,
            "projects.assignment.responsibility-invalid"
        );
        Period = period;
    }

    internal void EndWithProject(DateOnly endsOn)
    {
        if (Period.StartsOn > endsOn)
            throw new ProjectValidationException("projects.project.end-before-assignment");

        if (Period.EndsOn is null || Period.EndsOn > endsOn)
            Period = AssignmentPeriod.Create(Period.StartsOn, endsOn);
    }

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
