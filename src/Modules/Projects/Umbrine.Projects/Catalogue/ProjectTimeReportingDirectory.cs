using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Assignments;
using Umbrine.Projects.Contracts;
using Umbrine.Projects.Persistence;

namespace Umbrine.Projects.Catalogue;

internal sealed class ProjectTimeReportingDirectory(
    ProjectsDbContext db,
    IPersonnelDirectory personnel
) : IProjectTimeReportingDirectory, IOffboardingProjectHandover
{
    public async Task<Project?> FindProjectForWorkDateAsync(
        Guid personId,
        DateOnly workDate,
        Guid projectId,
        CancellationToken cancellationToken
    )
    {
        var projects = await ProjectQueries.LoadAsync(
            EligibleProjects(personId, workDate).Where(project => project.Id == projectId),
            cancellationToken
        );
        return projects.SingleOrDefault();
    }

    public async Task<IReadOnlyList<Project>> ListProjectsForWorkDateAsync(
        Guid personId,
        DateOnly workDate,
        CancellationToken cancellationToken
    ) => await ProjectQueries.LoadAsync(EligibleProjects(personId, workDate), cancellationToken);

    public async Task<IReadOnlyList<AssignedReportingProject>> ListAssignedReportingProjectsAsync(
        Guid personId,
        DateOnly startsOn,
        DateOnly endsOn,
        CancellationToken cancellationToken
    )
    {
        var assignments = await ProjectQueries
            .AssignmentsOverlapping(db, personId, startsOn, endsOn)
            .Select(assignment => new
            {
                assignment.ProjectId,
                assignment.Period.StartsOn,
                assignment.Period.EndsOn,
            })
            .ToArrayAsync(cancellationToken);
        var projectIds = assignments
            .Select(assignment => assignment.ProjectId)
            .Distinct()
            .ToArray();
        if (projectIds.Length == 0)
            return [];

        var projects = await ProjectQueries.LoadAsync(
            db.Projects.Where(project => projectIds.Contains(project.Id)),
            cancellationToken
        );
        var covered = assignments.ToLookup(
            assignment => assignment.ProjectId,
            assignment => new ReportingAssignmentWindow(
                assignment.StartsOn < startsOn ? startsOn : assignment.StartsOn,
                assignment.EndsOn is { } end && end < endsOn ? end : endsOn
            )
        );

        return projects
            .Where(project => project.Articles.Count > 0)
            .OrderBy(project => project.Id)
            .Select(project => new AssignedReportingProject(
                project.Id,
                project.Name,
                project.Articles.OrderBy(article => article.Id).ToArray(),
                covered[project.Id]
                    .Distinct()
                    .OrderBy(window => window.StartsOn)
                    .ThenBy(window => window.EndsOn)
                    .ToArray()
            ))
            .ToArray();
    }

    public async Task<IReadOnlyList<OffboardingProjectReview>> ListProjectReviewsAsync(
        Guid reviewerPersonId,
        CancellationToken cancellationToken
    ) =>
        await ReviewedProjects(reviewerPersonId)
            .OrderBy(project => project.Name)
            .ThenBy(project => project.Id)
            .Select(project => new OffboardingProjectReview(
                project.Id,
                project.Name,
                project.TimeReportReviewerPersonId == reviewerPersonId
                    ? OffboardingReviewerRole.Primary
                    : OffboardingReviewerRole.Substitute
            ))
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> ListReviewedProjectIdsAsync(
        Guid reviewerPersonId,
        CancellationToken cancellationToken
    ) =>
        await (await ReviewableProjectsAsync(reviewerPersonId, cancellationToken))
            .Select(project => project.Id)
            .OrderBy(id => id)
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyList<ReviewedProject>> ListReviewedProjectsAsync(
        Guid reviewerPersonId,
        CancellationToken cancellationToken
    ) =>
        await (await ReviewableProjectsAsync(reviewerPersonId, cancellationToken))
            .OrderBy(project => project.Name)
            .ThenBy(project => project.Id)
            .Select(project => new ReviewedProject(project.Id, project.Name))
            .ToArrayAsync(cancellationToken);

    public Task<IReadOnlyList<ProjectReviewDesignation>> ListReviewDesignationsAsync(
        CancellationToken cancellationToken
    ) => ListEffectiveReviewDesignationsAsync(db.Projects, cancellationToken);

    public async Task<IReadOnlyList<ProjectReviewDesignation>> ListReviewedProjectDesignationsAsync(
        Guid reviewerPersonId,
        CancellationToken cancellationToken
    ) =>
        await ListEffectiveReviewDesignationsAsync(
            await ReviewableProjectsAsync(reviewerPersonId, cancellationToken),
            cancellationToken
        );

    private async Task<
        IReadOnlyList<ProjectReviewDesignation>
    > ListEffectiveReviewDesignationsAsync(
        IQueryable<ProjectDefinition> scope,
        CancellationToken cancellationToken
    )
    {
        var rows = await scope
            .AsNoTracking()
            .Select(project => new
            {
                project.Id,
                project.Name,
                project.TimeReportReviewerPersonId,
                project.TimeReportReviewerReadmissionId,
                project.TimeReportSubstituteReviewerPersonId,
                project.TimeReportSubstituteReviewerReadmissionId,
                project.CustomerAccountId,
                CustomerAccountName = db
                    .CustomerAccounts.Where(account => account.Id == project.CustomerAccountId)
                    .Select(account => account.Name)
                    .FirstOrDefault(),
            })
            .ToArrayAsync(cancellationToken);
        var eligible = await ListActiveLinkedPeopleAsync(cancellationToken);
        return rows.Select(project => new ProjectReviewDesignation(
                project.Id,
                project.Name,
                new(
                    EligiblePerson(
                        project.TimeReportReviewerPersonId,
                        project.TimeReportReviewerReadmissionId,
                        eligible
                    ),
                    EligiblePerson(
                        project.TimeReportSubstituteReviewerPersonId,
                        project.TimeReportSubstituteReviewerReadmissionId,
                        eligible
                    )
                ),
                project.CustomerAccountId,
                project.CustomerAccountName
            ))
            .ToArray();
    }

    public async Task<IReadOnlyList<Guid>> ListAssignedPersonIdsAsync(
        Guid projectId,
        DateOnly startsOn,
        DateOnly endsOn,
        CancellationToken cancellationToken
    ) =>
        await db
            .Assignments.Where(assignment =>
                assignment.ProjectId == projectId
                && assignment.Period.StartsOn <= endsOn
                && (assignment.Period.EndsOn == null || assignment.Period.EndsOn >= startsOn)
            )
            .Select(assignment => assignment.PersonId)
            .Distinct()
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyList<Project>> ListInternalProjectsAsync(
        CancellationToken cancellationToken
    ) =>
        await ProjectQueries.LoadAsync(
            db.Projects.Where(project => project.CustomerAccountId == null),
            cancellationToken
        );

    public async Task<ProjectTimeReportReviewer?> FindReviewersAsync(
        Guid projectId,
        CancellationToken cancellationToken
    ) => (await ListReviewersAsync([projectId], cancellationToken)).GetValueOrDefault(projectId);

    public async Task<IReadOnlyDictionary<Guid, ProjectTimeReportReviewer>> ListReviewersAsync(
        Guid[] projectIds,
        CancellationToken cancellationToken
    ) =>
        (
            await ListEffectiveReviewDesignationsAsync(
                db.Projects.Where(project => projectIds.Contains(project.Id)),
                cancellationToken
            )
        ).ToDictionary(project => project.Id, project => project.Reviewers);

    public async Task<Guid?> FindOvertimeApproverAsync(
        Guid projectId,
        CancellationToken cancellationToken
    )
    {
        var project = await db
            .Projects.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == projectId, cancellationToken);
        if (project?.OvertimeApproverPersonId is not { } approver)
            return null;

        var eligible = await ListActiveLinkedPeopleAsync(cancellationToken);
        return EligiblePerson(approver, project.OvertimeApproverReadmissionId, eligible);
    }

    public async Task<
        IReadOnlyDictionary<Guid, OvertimeApproverDesignation>
    > ListOvertimeApproverDesignationsAsync(Guid[] projectIds, CancellationToken cancellationToken)
    {
        if (projectIds.Length == 0)
            return new Dictionary<Guid, OvertimeApproverDesignation>();

        var changes = db.Set<AuditRecord>()
            .Where(change =>
                change.SubjectType == "project"
                && change.Action == ProjectHistory.OvertimeApproverConfigured
            );
        // The assignment and its audit entry commit together. Read them in the same statement.
        var current = await db
            .Projects.Where(project =>
                projectIds.Contains(project.Id) && project.OvertimeApproverPersonId != null
            )
            .Select(project => new
            {
                project.Id,
                project.OvertimeApproverPersonId,
                project.OvertimeApproverReadmissionId,
                project.OvertimeApproverDesignationId,
                DesignatedAt = changes
                    .Where(change => change.Id == project.OvertimeApproverDesignationId)
                    .Select(change => (DateTimeOffset?)change.OccurredAt)
                    .FirstOrDefault(),
            })
            .ToArrayAsync(cancellationToken);
        var eligible = await ListActiveLinkedPeopleAsync(cancellationToken);
        var result = new Dictionary<Guid, OvertimeApproverDesignation>();
        foreach (var project in current)
            if (
                EligiblePerson(
                    project.OvertimeApproverPersonId,
                    project.OvertimeApproverReadmissionId,
                    eligible
                ) is
                { } personId
            )
                result.Add(
                    project.Id,
                    new(personId, project.OvertimeApproverDesignationId, project.DesignatedAt)
                );

        return result;
    }

    public async Task<IReadOnlyDictionary<Guid, ProjectDesignationTimes>> ListDesignationTimesAsync(
        Guid[] projectIds,
        CancellationToken cancellationToken
    )
    {
        if (projectIds.Length == 0)
            return new Dictionary<Guid, ProjectDesignationTimes>();

        var history = db.Set<AuditRecord>().Where(change => change.SubjectType == "project");
        // Each designation and its audit entry commit together, so the ids join in one statement.
        var rows = await db
            .Projects.AsNoTracking()
            .Where(project =>
                projectIds.Contains(project.Id)
                && (
                    project.TimeReportReviewerDesignationId != null
                    || project.OvertimeApproverDesignationId != null
                )
            )
            .Select(project => new
            {
                project.Id,
                project.TimeReportReviewerPersonId,
                project.TimeReportReviewerReadmissionId,
                project.TimeReportSubstituteReviewerPersonId,
                project.TimeReportSubstituteReviewerReadmissionId,
                project.OvertimeApproverPersonId,
                project.OvertimeApproverReadmissionId,
                project.TimeReportReviewerDesignationId,
                project.OvertimeApproverDesignationId,
                ReviewersConfiguredAt = history
                    .Where(change =>
                        change.Id == project.TimeReportReviewerDesignationId
                        && change.Action == ProjectHistory.TimeReportReviewerConfigured
                    )
                    .Select(change => (DateTimeOffset?)change.OccurredAt)
                    .FirstOrDefault(),
                OvertimeApproverConfiguredAt = history
                    .Where(change =>
                        change.Id == project.OvertimeApproverDesignationId
                        && change.Action == ProjectHistory.OvertimeApproverConfigured
                    )
                    .Select(change => (DateTimeOffset?)change.OccurredAt)
                    .FirstOrDefault(),
            })
            .ToArrayAsync(cancellationToken);
        if (rows.Length == 0)
            return new Dictionary<Guid, ProjectDesignationTimes>();

        var eligible = await ListActiveLinkedPeopleAsync(cancellationToken);
        var unavailable = rows.SelectMany(row =>
                new[]
                {
                    (row.TimeReportReviewerPersonId, row.TimeReportReviewerReadmissionId),
                    (
                        row.TimeReportSubstituteReviewerPersonId,
                        row.TimeReportSubstituteReviewerReadmissionId
                    ),
                    (row.OvertimeApproverPersonId, row.OvertimeApproverReadmissionId),
                }
            )
            .Where(role => EligiblePerson(role.Item1, role.Item2, eligible) is null)
            .Select(role => role.Item1)
            .OfType<Guid>()
            .ToHashSet();
        var notBefore = rows.SelectMany(row =>
                new[] { row.ReviewersConfiguredAt, row.OvertimeApproverConfiguredAt }
            )
            .Min();
        var losses =
            unavailable.Count != 0 && notBefore is { } earliest
                ? await personnel.ListAccountAvailabilityLossesAsync(
                    [.. unavailable],
                    earliest,
                    cancellationToken
                )
                : null;
        return rows.ToDictionary(
            row => row.Id,
            row => new ProjectDesignationTimes(
                Timing(
                    row.TimeReportReviewerDesignationId,
                    row.ReviewersConfiguredAt,
                    (row.TimeReportReviewerPersonId, row.TimeReportReviewerReadmissionId),
                    (
                        row.TimeReportSubstituteReviewerPersonId,
                        row.TimeReportSubstituteReviewerReadmissionId
                    )
                ),
                Timing(
                    row.OvertimeApproverDesignationId,
                    row.OvertimeApproverConfiguredAt,
                    (row.OvertimeApproverPersonId, row.OvertimeApproverReadmissionId)
                )
            )
        );

        ProjectDesignationTiming? Timing(
            Guid? occurrence,
            DateTimeOffset? configuredAt,
            params (Guid? PersonId, Guid? ReadmissionId)[] roles
        )
        {
            if (occurrence is not { } id || configuredAt is not { } configured)
                return null;

            var effectiveAt = configured;
            foreach (var (personId, readmissionId) in roles)
            {
                if (
                    personId is not { } person
                    || EligiblePerson(personId, readmissionId, eligible) is not null
                )
                    continue;

                // Readmission does not restore a designation. Use the first loss after the
                // configuration, so repeated suspension of that unconfirmed member cannot redate it.
                var lostAt = losses
                    ?[person].Where(at => at >= configured)
                    .Select(at => (DateTimeOffset?)at)
                    .Min();
                if (lostAt is { } loss && loss > effectiveAt)
                    effectiveAt = loss;
            }

            return new(id, effectiveAt);
        }
    }

    public async Task<IReadOnlyList<Guid>> ListOvertimeProjectIdsAsync(
        Guid personId,
        CancellationToken cancellationToken
    )
    {
        var eligible = await ListActiveLinkedPeopleAsync(cancellationToken);
        if (!eligible.TryGetValue(personId, out var person))
            return [];

        return await db
            .Projects.Where(project =>
                project.OvertimeApproverPersonId == personId
                && project.OvertimeApproverReadmissionId == person.ReadmissionId
            )
            .Select(project => project.Id)
            .ToArrayAsync(cancellationToken);
    }

    private async Task<IQueryable<ProjectDefinition>> ReviewableProjectsAsync(
        Guid personId,
        CancellationToken cancellationToken
    )
    {
        var eligible = await ListActiveLinkedPeopleAsync(cancellationToken);
        if (!eligible.TryGetValue(personId, out var person))
            return db.Projects.Where(_ => false);

        return db.Projects.Where(project =>
            (
                project.TimeReportReviewerPersonId == personId
                && project.TimeReportReviewerReadmissionId == person.ReadmissionId
            )
            || (
                project.TimeReportSubstituteReviewerPersonId == personId
                && project.TimeReportSubstituteReviewerReadmissionId == person.ReadmissionId
            )
        );
    }

    private async Task<Dictionary<Guid, PersonnelDirectoryEntry>> ListActiveLinkedPeopleAsync(
        CancellationToken cancellationToken
    ) =>
        (await personnel.ListAsync(cancellationToken))
            .Where(person => person.UserId is not null && person.IsAvailable)
            .ToDictionary(person => person.Id);

    private static Guid? EligiblePerson(
        Guid? personId,
        Guid? readmissionId,
        Dictionary<Guid, PersonnelDirectoryEntry> eligible
    ) =>
        personId is { } id
        && eligible.TryGetValue(id, out var person)
        && person.ReadmissionId == readmissionId
            ? id
            : null;

    private IQueryable<ProjectDefinition> ReviewedProjects(Guid reviewerPersonId) =>
        db.Projects.Where(project =>
            project.TimeReportReviewerPersonId == reviewerPersonId
            || project.TimeReportSubstituteReviewerPersonId == reviewerPersonId
        );

    private IQueryable<ProjectDefinition> EligibleProjects(Guid personId, DateOnly workDate)
    {
        var eligibleIds = ProjectQueries
            .AssignmentsOverlapping(db, personId, workDate, workDate)
            .Select(assignment => assignment.ProjectId);

        return db.Projects.Where(project => eligibleIds.Contains(project.Id));
    }
}
