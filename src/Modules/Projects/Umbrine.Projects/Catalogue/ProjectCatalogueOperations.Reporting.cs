using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.Catalogue;

internal sealed partial class ProjectCatalogueOperations
{
    public async Task<ProjectArticle> AddArticleAsync(
        Guid projectId,
        AddProjectArticle request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageCatalogueAsync(cancellationToken);
        var project = await LoadProjectAsync(projectId, cancellationToken);

        var article = project.AddArticle(request.Name);
        db.Articles.Add(article);
        var result = new ProjectArticle(article.Id, article.Name);
        await SaveArticleAsync("projects.article.created", project.Id, result, cancellationToken);
        return result;
    }

    public async Task<ProjectArticle> RenameArticleAsync(
        Guid projectId,
        Guid articleId,
        RenameProjectArticle request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageCatalogueAsync(cancellationToken);
        var project = await LoadProjectAsync(projectId, cancellationToken);

        var (article, changed) = project.RenameArticle(
            articleId,
            request.Name,
            request.ExpectedName
        );
        var result = new ProjectArticle(article.Id, article.Name);
        if (changed)
            await SaveArticleAsync(
                "projects.article.renamed",
                project.Id,
                result,
                cancellationToken
            );

        return result;
    }

    public async Task<IReadOnlyList<ProjectAssignmentCandidate>> ListReviewerCandidatesAsync(
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageCatalogueAsync(cancellationToken);

        return (await ListActiveLinkedPeopleAsync(cancellationToken))
            .Select(person => new ProjectAssignmentCandidate(
                person.Id,
                person.DisplayName,
                person.Slug
            ))
            .ToArray();
    }

    public async Task<ProjectTimeReportReviewer> GetTimeReportReviewerAsync(
        Guid projectId,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageCatalogueAsync(cancellationToken);

        var project = await LoadProjectAsync(projectId, cancellationToken);
        var eligible = await ActiveLinkedPeopleByIdAsync(cancellationToken);
        return ToReviewerSettings(project, eligible);
    }

    public async Task<ProjectTimeReportReviewer> ConfigureTimeReportReviewerAsync(
        Guid projectId,
        ConfigureProjectTimeReportReviewer request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageCatalogueAsync(cancellationToken);
        var project = await db.Projects.SingleOrDefaultAsync(
            item => item.Id == projectId,
            cancellationToken
        ) ?? throw new ProjectNotFoundException();

        var next = new ProjectTimeReportReviewer(request.PersonId, request.SubstitutePersonId);
        ProjectDefinition.ValidateTimeReportReviewers(next);

        var expected = new ProjectTimeReportReviewer(
            request.ExpectedPersonId,
            request.ExpectedSubstitutePersonId
        );
        var prior = project.Reviewers();
        Dictionary<Guid, PersonnelDirectoryEntry> eligible =
            next.ConfiguredPersonIds().Count == 0
                ? []
                : await ActiveLinkedPeopleByIdAsync(cancellationToken);
        if (
            (
                next.PersonId is { } newPrimary
                && newPrimary != prior.PersonId
                && !eligible.ContainsKey(newPrimary)
            )
            || (
                next.SubstitutePersonId is { } newSubstitute
                && newSubstitute != prior.SubstitutePersonId
                && !eligible.ContainsKey(newSubstitute)
            )
        )
            throw new ProjectNotFoundException();

        var primaryReadmissionId = CurrentReadmissionId(next.PersonId, eligible);
        var substituteReadmissionId = CurrentReadmissionId(next.SubstitutePersonId, eligible);
        if (
            (
                request.ConfirmPrimaryReadmissionId is { } primary
                && (prior.PersonId != next.PersonId || primaryReadmissionId != primary)
            )
            || (
                request.ConfirmSubstituteReadmissionId is { } substitute
                && (
                    prior.SubstitutePersonId != next.SubstitutePersonId
                    || substituteReadmissionId != substitute
                )
            )
        )
            throw new ProjectReviewerConflictException();

        var nextPrimaryReadmission =
            prior.PersonId != next.PersonId || request.ConfirmPrimaryReadmissionId.HasValue
                ? primaryReadmissionId
                : project.TimeReportReviewerReadmissionId;
        var nextSubstituteReadmission =
            prior.SubstitutePersonId != next.SubstitutePersonId
            || request.ConfirmSubstituteReadmissionId.HasValue
                ? substituteReadmissionId
                : project.TimeReportSubstituteReviewerReadmissionId;
        var designationId = Guid.CreateVersion7(clock.GetUtcNow());
        if (
            !project.ConfigureTimeReportReviewers(
                next,
                expected,
                nextPrimaryReadmission,
                nextSubstituteReadmission,
                designationId
            )
        )
            return ToReviewerSettings(project, eligible);

        try
        {
            await history.SaveAsync(
                ProjectHistory.TimeReportReviewerConfigured,
                "project",
                project.Id,
                new
                {
                    PreviousPersonId = prior.PersonId,
                    PersonId = next.PersonId,
                    PreviousSubstitutePersonId = prior.SubstitutePersonId,
                    SubstitutePersonId = next.SubstitutePersonId,
                    project.TimeReportReviewerReadmissionId,
                    project.TimeReportSubstituteReviewerReadmissionId,
                },
                cancellationToken,
                occurrenceId: designationId
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ProjectReviewerConflictException();
        }

        return ToReviewerSettings(project, eligible);
    }

    private async Task<Dictionary<Guid, PersonnelDirectoryEntry>> ActiveLinkedPeopleByIdAsync(
        CancellationToken cancellationToken
    ) => (await ListActiveLinkedPeopleAsync(cancellationToken)).ToDictionary(person => person.Id);

    private static ProjectTimeReportReviewer ToReviewerSettings(
        ProjectDefinition project,
        Dictionary<Guid, PersonnelDirectoryEntry> eligible
    ) =>
        new(
            project.TimeReportReviewerPersonId,
            project.TimeReportSubstituteReviewerPersonId,
            ReadmissionToApprove(
                CurrentReadmissionId(project.TimeReportReviewerPersonId, eligible),
                project.TimeReportReviewerReadmissionId
            ),
            ReadmissionToApprove(
                CurrentReadmissionId(project.TimeReportSubstituteReviewerPersonId, eligible),
                project.TimeReportSubstituteReviewerReadmissionId
            )
        );

    private static Guid? ReadmissionToApprove(Guid? current, Guid? confirmed) =>
        current != confirmed ? current : null;

    private static Guid? CurrentReadmissionId(
        Guid? personId,
        Dictionary<Guid, PersonnelDirectoryEntry> eligible
    ) => personId is { } id ? eligible.GetValueOrDefault(id)?.ReadmissionId : null;

    private async Task<PersonnelDirectoryEntry[]> ListActiveLinkedPeopleAsync(
        CancellationToken cancellationToken
    ) =>
        (await personnel.ListAsync(cancellationToken))
            .Where(person => person.UserId is not null && person.IsAvailable)
            .ToArray();

    private async Task SaveArticleAsync(
        string action,
        Guid projectId,
        ProjectArticle article,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await history.SaveAsync(
                action,
                "reporting-article",
                article.Id,
                new { ProjectId = projectId, article.Name },
                cancellationToken
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ProjectArticleConflictException();
        }
    }
}
