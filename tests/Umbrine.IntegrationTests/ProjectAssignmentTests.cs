using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class ProjectAssignmentTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Projects_AssignmentsAndArticleEligibility_RespectDateAndTenantBoundaries()
    {
        var subject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(subject);
        await using var global = fixture.Services(owner.Id, null);
        var access = global.GetRequiredService<IOrganizationAccess>();
        var organization = await access.CreateAsync("Project delivery", Token);
        var otherOrganization = await access.CreateAsync("Separate project delivery", Token);
        await using var scope = fixture.Services(owner.Id, organization.Id);
        await using var otherScope = fixture.Services(owner.Id, otherOrganization.Id);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        var path = $"/api/organizations/{organization.Slug}/projects";
        using var client = fixture.Client(subject);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.GetAsync($"{path}/catalogue", Token)).StatusCode
        );
        Assert.Empty(
            (await client.GetFromJsonAsync<Project[]>($"{path}/mine?workDate=2026-11-09", Token))!
        );

        foreach (
            var permission in new[]
            {
                ProjectPermissions.ManageCatalogue,
                PersonnelPermissions.Manage,
                PersonnelPermissions.LinkAccounts,
            }
        )
            await grants.ChangeAsync(owner.Id, new(permission, true, 0), Token);

        var people = scope.GetRequiredService<IPeople>();
        var person = await people.CreateAsync(new("Riley", null), Token);
        person = await people.ApplyAsync(person.Slug, person.Version, Token);
        person = await people.LinkAccountAsync(person.Slug, new(owner.Id, person.Version), Token);

        var draft = await people.CreateAsync(new("Draft only", null), Token);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.GetAsync($"{path}/assignment-candidates", Token)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await client.PostAsJsonAsync(
                    $"{path}/customer-accounts",
                    new CreateCustomerAccount("Northstar"),
                    Token
                )
            ).StatusCode
        );
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);

        var foreignGrants = otherScope.GetRequiredService<IBusinessPermissions>();
        await foreignGrants.ChangeAsync(
            owner.Id,
            new(ProjectPermissions.ManageCatalogue, true, 0),
            Token
        );
        var foreignAccount = await otherScope
            .GetRequiredService<IProjectCatalogue>()
            .CreateCustomerAccountAsync(new("Foreign account"), Token);

        Assert.Equal(
            HttpStatusCode.NotFound,
            (
                await client.PostAsJsonAsync(
                    path,
                    new CreateProject("Foreign", foreignAccount.Id),
                    Token
                )
            ).StatusCode
        );

        var account = await ReadAsync<CustomerAccount>(
            await client.PostAsJsonAsync(
                $"{path}/customer-accounts",
                new CreateCustomerAccount("Northstar"),
                Token
            )
        );
        var project = await ReadAsync<Project>(
            await client.PostAsJsonAsync(path, new CreateProject("Atlas", account.Id), Token)
        );
        var internalProject = await ReadAsync<Project>(
            await client.PostAsJsonAsync(path, new CreateProject("Mentoring", null), Token)
        );
        Assert.Equal(account.Id, project.CustomerAccountId);
        Assert.Null(internalProject.CustomerAccountId);
        Assert.Empty(project.Articles);

        var articlesPath = $"{path}/{project.Id:D}/articles";
        var development = await ReadAsync<ProjectArticle>(
            await client.PostAsJsonAsync(articlesPath, new AddProjectArticle("Development"), Token)
        );
        var testing = await ReadAsync<ProjectArticle>(
            await client.PostAsJsonAsync(articlesPath, new AddProjectArticle("Testing"), Token)
        );
        using var duplicateArticle = await client.PostAsJsonAsync(
            articlesPath,
            new AddProjectArticle(" testing "),
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, duplicateArticle.StatusCode);

        var testingNamePath = $"{articlesPath}/{testing.Id:D}/name";
        using var foreignArticle = await client.PutAsJsonAsync(
            $"{path}/{internalProject.Id:D}/articles/{testing.Id:D}/name",
            new RenameProjectArticle("QA", testing.Name),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, foreignArticle.StatusCode);
        var renamedArticle = await ReadAsync<ProjectArticle>(
            await client.PutAsJsonAsync(
                testingNamePath,
                new RenameProjectArticle("Quality assurance", testing.Name),
                Token
            )
        );
        Assert.Equal(new ProjectArticle(testing.Id, "Quality assurance"), renamedArticle);
        using var staleArticle = await client.PutAsJsonAsync(
            testingNamePath,
            new RenameProjectArticle("QA", testing.Name),
            Token
        );
        Assert.Equal(HttpStatusCode.Conflict, staleArticle.StatusCode);

        var reviewerPath = $"{path}/{project.Id:D}/time-report-reviewer";
        Assert.Equal(
            new ProjectTimeReportReviewer(null),
            await client.GetFromJsonAsync<ProjectTimeReportReviewer>(reviewerPath, Token)
        );
        Assert.Equal(
            new ProjectAssignmentCandidate(person.Id, "Riley", person.Slug),
            Assert.Single(
                (
                    await client.GetFromJsonAsync<ProjectAssignmentCandidate[]>(
                        $"{path}/reviewer-candidates",
                        Token
                    )
                )!
            )
        );
        using var draftReviewer = await client.PutAsJsonAsync(
            reviewerPath,
            new ConfigureProjectTimeReportReviewer(draft.Id, null),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, draftReviewer.StatusCode);
        Assert.Equal(
            new ProjectTimeReportReviewer(person.Id),
            await ReadAsync<ProjectTimeReportReviewer>(
                await client.PutAsJsonAsync(
                    reviewerPath,
                    new ConfigureProjectTimeReportReviewer(person.Id, null),
                    Token
                )
            )
        );
        using var duplicateReviewer = await client.PutAsJsonAsync(
            reviewerPath,
            new ConfigureProjectTimeReportReviewer(person.Id, person.Id, person.Id),
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, duplicateReviewer.StatusCode);
        using var missingPrimary = await client.PutAsJsonAsync(
            reviewerPath,
            new ConfigureProjectTimeReportReviewer(null, person.Id, person.Id),
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, missingPrimary.StatusCode);
        using var ineligibleSubstitute = await client.PutAsJsonAsync(
            reviewerPath,
            new ConfigureProjectTimeReportReviewer(person.Id, person.Id, draft.Id),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, ineligibleSubstitute.StatusCode);

        using var staleReviewer = await client.PutAsJsonAsync(
            reviewerPath,
            new ConfigureProjectTimeReportReviewer(null, null),
            Token
        );
        Assert.Equal(HttpStatusCode.Conflict, staleReviewer.StatusCode);
        var directory = scope.GetRequiredService<IProjectTimeReportingDirectory>();
        Assert.Equal(
            new ProjectTimeReportReviewer(person.Id),
            await directory.FindReviewersAsync(project.Id, Token)
        );
        Assert.Equal(
            project.Id,
            Assert.Single(await directory.ListReviewedProjectIdsAsync(person.Id, Token))
        );
        var foreignDirectory = otherScope.GetRequiredService<IProjectTimeReportingDirectory>();
        Assert.Null(await foreignDirectory.FindReviewersAsync(project.Id, Token));
        Assert.Empty(await foreignDirectory.ListReviewedProjectIdsAsync(person.Id, Token));

        var startsOn = new DateOnly(2026, 11, 10);
        var request = new CreateProjectAssignment(person.Id, "Developer", startsOn, null);
        var assignmentPath = $"{path}/{project.Id:D}/assignments";
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.PostAsJsonAsync(assignmentPath, request, Token)).StatusCode
        );
        await grants.ChangeAsync(
            owner.Id,
            new(ProjectPermissions.ManageAssignments, true, 0),
            Token
        );
        var candidates = await client.GetFromJsonAsync<ProjectAssignmentCandidate[]>(
            $"{path}/assignment-candidates",
            Token
        );
        Assert.Equal(
            new ProjectAssignmentCandidate(person.Id, "Riley", person.Slug),
            Assert.Single(candidates!)
        );
        Assert.Equal(
            HttpStatusCode.UnprocessableEntity,
            (
                await client.PostAsJsonAsync(
                    assignmentPath,
                    request with
                    {
                        EndsOn = startsOn.AddDays(-1),
                    },
                    Token
                )
            ).StatusCode
        );
        var assignment = await ReadAsync<ProjectAssignment>(
            await client.PostAsJsonAsync(assignmentPath, request, Token)
        );
        var overlapping = await ReadAsync<ProjectAssignment>(
            await client.PostAsJsonAsync(
                assignmentPath,
                request with
                {
                    Responsibility = "Reviewer",
                    EndsOn = startsOn,
                },
                Token
            )
        );
        Assert.NotEqual(assignment.Id, overlapping.Id);
        Assert.Empty(
            (await client.GetFromJsonAsync<Project[]>($"{path}/mine?workDate=2026-11-09", Token))!
        );
        var eligible = Assert.Single(
            (await client.GetFromJsonAsync<Project[]>($"{path}/mine?workDate=2026-11-10", Token))!
        );
        Assert.Equal(project.Id, eligible.Id);
        Assert.Equal([development, renamedArticle], eligible.Articles.ToArray());
        Assert.Null(
            await directory.FindProjectForWorkDateAsync(
                person.Id,
                startsOn.AddDays(-1),
                project.Id,
                Token
            )
        );
        var sourceProject = await directory.FindProjectForWorkDateAsync(
            person.Id,
            startsOn,
            project.Id,
            Token
        );
        Assert.Equal(eligible.Id, sourceProject?.Id);
        Assert.Equal(eligible.Articles.ToArray(), sourceProject!.Articles.ToArray());

        var namePath = $"{path}/{project.Id:D}/name";
        var renamed = await ReadAsync<Project>(
            await client.PutAsJsonAsync(
                namePath,
                new RenameProject("Atlas Delivery", project.Name),
                Token
            )
        );
        Assert.Equal("Atlas Delivery", renamed.Name);
        Assert.Equal(project.Id, renamed.Id);
        Assert.Equal(eligible.Articles.ToArray(), renamed.Articles.ToArray());

        using var staleRename = await client.PutAsJsonAsync(
            namePath,
            new RenameProject("Obsolete name", project.Name),
            Token
        );
        Assert.Equal(HttpStatusCode.Conflict, staleRename.StatusCode);

        var endPath = $"{assignmentPath}/{assignment.Id:D}/end";
        using var invalidEnd = await client.PutAsJsonAsync(
            endPath,
            new EndProjectAssignment(startsOn.AddDays(-1)),
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalidEnd.StatusCode);
        var end = new EndProjectAssignment(startsOn.AddDays(1));
        var ended = await ReadAsync<ProjectAssignment>(
            await client.PutAsJsonAsync(endPath, end, Token)
        );
        Assert.Equal(end.EndsOn, ended.EndsOn);
        Assert.Equal(
            ended,
            await ReadAsync<ProjectAssignment>(await client.PutAsJsonAsync(endPath, end, Token))
        );
        Assert.Equal(
            HttpStatusCode.Conflict,
            (
                await client.PutAsJsonAsync(
                    endPath,
                    new EndProjectAssignment(end.EndsOn.AddDays(1)),
                    Token
                )
            ).StatusCode
        );
        Assert.Single(
            (await client.GetFromJsonAsync<Project[]>($"{path}/mine?workDate=2026-11-11", Token))!
        );
        Assert.Empty(
            (await client.GetFromJsonAsync<Project[]>($"{path}/mine?workDate=2026-11-12", Token))!
        );
        Assert.Equal(
            2,
            (await client.GetFromJsonAsync<ProjectAssignment[]>(assignmentPath, Token))!.Length
        );
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        using (response)
        {
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<T>(Token))!;
        }
    }

    private sealed record Session(string CsrfToken);
}
