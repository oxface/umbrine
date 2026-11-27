using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Projects.Assignments;
using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.Imports;

internal sealed partial class ProjectImportOperations
{
    private async Task<ImportPlan> PrepareAssignmentsAsync(
        string csv,
        CancellationToken cancellationToken
    )
    {
        var input = BaselineCsv.Read(
            csv,
            "project_assignment_source_key_v1",
            "project_source_key",
            "person_source_key",
            "responsibility",
            "starts_on",
            "ends_on"
        );
        var keys = input.Rows.Select(row => row.SourceKey).ToArray();
        var projectKeys = input.Rows.Select(row => row.Fields[1].Trim()).Distinct().ToArray();
        var personKeys = input.Rows.Select(row => row.Fields[2].Trim()).Distinct().ToArray();
        var assignments = await db
            .Assignments.Where(item =>
                item.ImportSourceKey != null && keys.Contains(item.ImportSourceKey)
            )
            .ToDictionaryAsync(item => item.ImportSourceKey!, cancellationToken);
        var projects = await db
            .Projects.AsNoTracking()
            .Where(item =>
                item.ImportSourceKey != null && projectKeys.Contains(item.ImportSourceKey)
            )
            .ToDictionaryAsync(item => item.ImportSourceKey!, cancellationToken);
        var profiles = (await people.ResolveAsync(personKeys, cancellationToken)).ToDictionary(
            item => item.SourceKey
        );
        var state = new
        {
            db.OrganizationId,
            Assignments = assignments
                .Values.OrderBy(item => item.Id)
                .Select(item => new
                {
                    item.Id,
                    item.ImportSourceKey,
                    item.ProjectId,
                    item.PersonId,
                    item.Responsibility,
                    item.Period.StartsOn,
                    item.Period.EndsOn,
                }),
            Projects = projects
                .Values.OrderBy(item => item.Id)
                .Select(item => new
                {
                    item.Id,
                    item.ImportSourceKey,
                    item.Name,
                    item.Status,
                }),
            People = profiles.Values.OrderBy(item => item.Id),
        };

        return PrepareRows(
            csv,
            input,
            state,
            row =>
            {
                if (!projects.TryGetValue(row.Fields[1].Trim(), out var project))
                    throw new ProjectValidationException("import.assignment-project-missing");
                if (!profiles.TryGetValue(row.Fields[2].Trim(), out var person))
                    throw new ProjectValidationException("import.assignment-person-missing");

                var responsibility = ProjectLabels.Require(
                    row.Fields[3],
                    "projects.assignment.responsibility-invalid"
                );
                var period = AssignmentPeriod.Create(
                    ReadDate(row.Fields[4].Trim()),
                    row.Fields[5].Trim() is { Length: > 0 } end ? ReadDate(end) : null
                );
                var details = FormattableString.Invariant(
                    $"{project.Name} · {responsibility} · {period.StartsOn:yyyy-MM-dd} – {period.EndsOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "…"}"
                );
                var existing = assignments.GetValueOrDefault(row.SourceKey);
                if (existing is null)
                {
                    project.EnsureActive();
                    return (
                        ToResult(row, person.DisplayName, details, BaselineImportAction.Create),
                        () =>
                            CreateImportedAssignment(
                                row.SourceKey,
                                project.Id,
                                person.Id,
                                period,
                                responsibility
                            )
                    );
                }

                if (
                    existing.ProjectId != project.Id
                    || existing.PersonId != person.Id
                    || existing.Period.StartsOn != period.StartsOn
                )
                    throw new ProjectValidationException(
                        "import.project-assignment-identity-changed"
                    );
                if (existing.Responsibility == responsibility && existing.Period == period)
                    return (
                        ToResult(row, person.DisplayName, details, BaselineImportAction.Unchanged),
                        null
                    );

                project.EnsureActive();
                return (
                    ToResult(row, person.DisplayName, details, BaselineImportAction.Update),
                    () => CorrectImportedAssignment(existing, row.SourceKey, period, responsibility)
                );
            }
        );
    }

    private void CreateImportedAssignment(
        string sourceKey,
        Guid projectId,
        Guid personId,
        AssignmentPeriod period,
        string responsibility
    )
    {
        var assignment = Assignment.Create(
            db.OrganizationId,
            Guid.CreateVersion7(),
            projectId,
            personId,
            period,
            responsibility,
            sourceKey
        );
        db.Assignments.Add(assignment);
        history.Stage(
            "projects.assignment.imported",
            "assignment",
            assignment.Id,
            new
            {
                SourceKey = sourceKey,
                assignment.ProjectId,
                assignment.PersonId,
                assignment.Responsibility,
                period.StartsOn,
                period.EndsOn,
            }
        );
    }

    private void CorrectImportedAssignment(
        Assignment assignment,
        string sourceKey,
        AssignmentPeriod period,
        string responsibility
    )
    {
        var previousResponsibility = assignment.Responsibility;
        var previousEndsOn = assignment.Period.EndsOn;
        assignment.CorrectImportedDetails(period, responsibility);
        history.Stage(
            "projects.assignment.imported",
            "assignment",
            assignment.Id,
            new
            {
                SourceKey = sourceKey,
                assignment.ProjectId,
                assignment.PersonId,
                PreviousResponsibility = previousResponsibility,
                PreviousEndsOn = previousEndsOn,
                assignment.Responsibility,
                period.StartsOn,
                period.EndsOn,
            }
        );
    }

    private static DateOnly ReadDate(string value) =>
        DateOnly.TryParseExact(
            value,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var date
        )
            ? date
            : throw new ProjectValidationException("import.relationship-date-format");
}
