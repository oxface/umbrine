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

        return await db
                .Projects.Where(project => project.Id == projectId)
                .Select(project => new ProjectTimeReportReviewer(
                    project.TimeReportReviewerPersonId,
                    project.TimeReportSubstituteReviewerPersonId
                ))
                .SingleOrDefaultAsync(cancellationToken)
            ?? throw new ProjectNotFoundException();
    }

    public async Task<ProjectTimeReportReviewer> ConfigureTimeReportReviewerAsync(
        Guid projectId,
        ConfigureProjectTimeReportReviewer request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageCatalogueAsync(cancellationToken);
        var project =
            await db.Projects.SingleOrDefaultAsync(item => item.Id == projectId, cancellationToken)
            ?? throw new ProjectNotFoundException();

        var next = new ProjectTimeReportReviewer(request.PersonId, request.SubstitutePersonId);
        var expected = new ProjectTimeReportReviewer(
            request.ExpectedPersonId,
            request.ExpectedSubstitutePersonId
        );
        var requestedPeople = next.ConfiguredPersonIds();
        if (requestedPeople.Count != 0)
        {
            var eligible = (await ListActiveLinkedPeopleAsync(cancellationToken))
                .Select(person => person.Id)
                .ToHashSet();
            if (!requestedPeople.All(eligible.Contains))
                throw new ProjectNotFoundException();
        }

        var prior = project.Reviewers();
        if (!project.ConfigureTimeReportReviewers(next, expected))
            return prior;

        try
        {
            await history.SaveAsync(
                "projects.time-report-reviewer.configured",
                "project",
                project.Id,
                new
                {
                    PreviousPersonId = prior.PersonId,
                    PersonId = next.PersonId,
                    PreviousSubstitutePersonId = prior.SubstitutePersonId,
                    SubstitutePersonId = next.SubstitutePersonId,
                },
                cancellationToken
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ProjectReviewerConflictException();
        }

        return next;
    }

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
