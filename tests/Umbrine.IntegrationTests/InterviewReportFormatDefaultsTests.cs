using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class InterviewReportFormatDefaultsTests(FoundationFixture fixture)
{
    private const string Permission = "hiring.interview-report-format.configure";
    private const string SummaryFormat = "Use Strengths and Risks headings.\nUse short bullets.";
    private const string FindingFormat = "Use an Observation: label and short paragraphs.";
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task InterviewReportFormatDefaults_AuthenticatedSettings_RequireScopedConfigurationGrant()
    {
        var subject = Guid.NewGuid().ToString("D");
        var owner = await fixture.Account(subject);
        var organization = await CreateOrganizationAsync(owner.Id);
        var other = await CreateOrganizationAsync(owner.Id);
        using var client = fixture.Client(subject);
        var session = await client.GetFromJsonAsync<TestSession>("/api/session", Token);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session!.CsrfToken);
        var path = SettingsPath(organization.Slug);
        var request = new
        {
            expectedVersion = 0,
            overallSummary = SummaryFormat,
            criterionFinding = FindingFormat,
        };

        await using var selected = fixture.Services(owner.Id, organization.Id);
        var permissions = selected.GetRequiredService<IBusinessPermissions>();
        var review = await permissions.ChangeAsync(
            owner.Id,
            new(OpeningPermissions.Review, true, 0),
            Token
        );
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(path, Token)).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.PutAsJsonAsync(path, request, Token)).StatusCode
        );

        await permissions.ChangeAsync(
            owner.Id,
            new(OpeningPermissions.Review, false, review.Version),
            Token
        );
        await permissions.ChangeAsync(owner.Id, new(Permission, true, 0), Token);
        using var withoutCsrf = fixture.Client(subject);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await withoutCsrf.PutAsJsonAsync(path, request, Token)).StatusCode
        );
        Assert.Equal(
            new Settings(0, null, null),
            await client.GetFromJsonAsync<Settings>(path, Token)
        );
        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PutAsJsonAsync(path, request, Token)).StatusCode
        );
        Assert.Equal(
            new Settings(1, SummaryFormat, FindingFormat),
            await client.GetFromJsonAsync<Settings>(path, Token)
        );
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await client.PutAsJsonAsync(path, request, Token)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.PutAsJsonAsync(SettingsPath(other.Slug), request, Token)).StatusCode
        );

        Assert.Equal(
            HttpStatusCode.UnprocessableEntity,
            (
                await client.PutAsJsonAsync(
                    path,
                    new { expectedVersion = 1, overallSummary = new string('a', 16001) },
                    Token
                )
            ).StatusCode
        );
        var clearSummary = new { expectedVersion = 1, criterionFinding = FindingFormat };
        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PutAsJsonAsync(path, clearSummary, Token)).StatusCode
        );
        Assert.Equal(
            new Settings(2, null, FindingFormat),
            await client.GetFromJsonAsync<Settings>(path, Token)
        );
    }

    private async Task<OrganizationSummary> CreateOrganizationAsync(Guid user)
    {
        await using var global = fixture.Services(user, null);
        return await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync($"Format {Guid.NewGuid():N}", Token);
    }

    private static string SettingsPath(string slug) =>
        $"/api/organizations/{slug}/hiring/interview-report-format-defaults";

    private sealed record Settings(long Version, string? OverallSummary, string? CriterionFinding);

    private sealed record TestSession(string CsrfToken);
}
