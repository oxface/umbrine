using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class ProjectTeamTests(FoundationFixture fixture)
{
    private sealed record Session(string CsrfToken);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Teams_ChangingRosterAndProjectLinks_PreservesDatedAssignments()
    {
        var subject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(subject);
        await using var global = fixture.Services(owner.Id, null);
        var organizations = global.GetRequiredService<IOrganizationAccess>();
        var organization = await organizations.CreateAsync("Project teams", Token);
        var other = await organizations.CreateAsync("Different organization", Token);
        await using var scope = fixture.Services(owner.Id, organization.Id);
        await using var otherScope = fixture.Services(owner.Id, other.Id);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        var projectsPath = $"/api/organizations/{organization.Slug}/projects";
        var teamsPath = $"{projectsPath}/teams";
        using var client = fixture.Client(subject);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.GetAsync(teamsPath, Token)).StatusCode
        );
        await grants.ChangeAsync(owner.Id, new(ProjectPermissions.ManageCatalogue, true, 0), Token);
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        Assert.Empty((await client.GetFromJsonAsync<ProjectTeam[]>(teamsPath, Token))!);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await client.PostAsJsonAsync(teamsPath, new CreateProjectTeam("Platform"), Token)
            ).StatusCode
        );

        foreach (
            var permission in new[]
            {
                ProjectPermissions.ManageAssignments,
                PersonnelPermissions.Manage,
                PersonnelPermissions.LinkAccounts,
            }
        )
            await grants.ChangeAsync(owner.Id, new(permission, true, 0), Token);

        var people = scope.GetRequiredService<IPeople>();
        var person = await people.CreateAsync(new("Riley Chen", null), Token);
        person = await people.ApplyAsync(person.Slug, person.Version, Token);
        person = await people.LinkAccountAsync(person.Slug, new(owner.Id, person.Version), Token);
        var draft = await people.CreateAsync(new("Draft", null), Token);

        var catalogue = scope.GetRequiredService<IProjectCatalogue>();
        var atlas = await catalogue.CreateProjectAsync(new("Atlas", null), Token);
        var boreal = await catalogue.CreateProjectAsync(new("Boreal", null), Token);
        await otherScope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner.Id, new(ProjectPermissions.ManageCatalogue, true, 0), Token);
        var foreign = await otherScope
            .GetRequiredService<IProjectCatalogue>()
            .CreateProjectAsync(new("Foreign project", null), Token);

        var created = await client.PostAsJsonAsync(
            teamsPath,
            new CreateProjectTeam(" Platform "),
            Token
        );
        created.EnsureSuccessStatusCode();
        var team = (await created.Content.ReadFromJsonAsync<ProjectTeam>(Token))!;
        Assert.Equal("Platform", team.Name);
        var teamPath = $"{teamsPath}/{team.Id:D}";
        var renamed = await client.PutAsJsonAsync(
            $"{teamPath}/name",
            new RenameProjectTeam("Platform Engineering", "Platform"),
            Token
        );
        renamed.EnsureSuccessStatusCode();
        team = (await renamed.Content.ReadFromJsonAsync<ProjectTeam>(Token))!;
        Assert.Equal(
            HttpStatusCode.Conflict,
            (
                await client.PutAsJsonAsync(
                    $"{teamPath}/name",
                    new RenameProjectTeam("Stale", "Platform"),
                    Token
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.NotFound,
            (
                await client.GetAsync(
                    $"/api/organizations/{other.Slug}/projects/teams/{team.Id:D}",
                    Token
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.PutAsync($"{teamPath}/members/{draft.Id:D}", null, Token)).StatusCode
        );
        var memberPath = $"{teamPath}/members/{person.Id:D}";
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await client.PutAsync(memberPath, null, Token)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await client.PutAsync(memberPath, null, Token)).StatusCode
        );

        string LinkPath(Guid projectId) => $"{projectsPath}/{projectId:D}/teams/{team.Id:D}";
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.PutAsync(LinkPath(foreign.Id), null, Token)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await client.PutAsync(LinkPath(atlas.Id), null, Token)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await client.PutAsync(LinkPath(boreal.Id), null, Token)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await client.PutAsync(LinkPath(atlas.Id), null, Token)).StatusCode
        );

        var detail = (await client.GetFromJsonAsync<ProjectTeamDetail>(teamPath, Token))!;
        Assert.Equal(person.Id, Assert.Single(detail.Members).Id);
        Assert.Equal(["Atlas", "Boreal"], detail.Projects.Select(project => project.Name));
        var minePath = $"{projectsPath}/mine?workDate=2035-01-03";
        Assert.Empty((await client.GetFromJsonAsync<Project[]>(minePath, Token))!);

        var bulk = $"{projectsPath}/{atlas.Id:D}/assignments/team";
        var selection = new AssignProjectTeamMembers(
            team.Id,
            [person.Id, draft.Id],
            "Developer",
            new(2035, 1, 1),
            null
        );
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await client.PostAsJsonAsync(bulk, selection, Token)).StatusCode
        );
        Assert.Empty((await client.GetFromJsonAsync<Project[]>(minePath, Token))!);

        var assigned = await client.PostAsJsonAsync(
            bulk,
            selection with
            {
                PersonIds = [person.Id],
            },
            Token
        );
        assigned.EnsureSuccessStatusCode();
        Assert.Equal(
            person.Id,
            Assert
                .Single((await assigned.Content.ReadFromJsonAsync<ProjectAssignment[]>(Token))!)
                .PersonId
        );
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await client.DeleteAsync(memberPath, Token)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await client.DeleteAsync(LinkPath(atlas.Id), Token)).StatusCode
        );
        Assert.Equal(
            atlas.Id,
            Assert.Single((await client.GetFromJsonAsync<Project[]>(minePath, Token))!).Id
        );
        detail = (await client.GetFromJsonAsync<ProjectTeamDetail>(teamPath, Token))!;
        Assert.Empty(detail.Members);
        Assert.Equal(boreal.Id, Assert.Single(detail.Projects).Id);
        Assert.Empty(
            (
                await client.GetFromJsonAsync<ProjectTeam[]>(
                    $"{projectsPath}/{atlas.Id:D}/teams",
                    Token
                )
            )!
        );
        Assert.Equal(
            team,
            Assert.Single(
                (
                    await client.GetFromJsonAsync<ProjectTeam[]>(
                        $"{projectsPath}/{boreal.Id:D}/teams",
                        Token
                    )
                )!
            )
        );
    }
}
