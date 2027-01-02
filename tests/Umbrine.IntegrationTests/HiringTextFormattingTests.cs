using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Inference.Allowance;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class HiringTextFormattingTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task<(
        string Subject,
        Guid Owner,
        OrganizationSummary Organization,
        OpeningDetail Opening,
        ConsiderationDetail Case
    )> PrepareAsync()
    {
        var subject = "formatting-" + Guid.NewGuid();
        var owner = await fixture.Account(subject);
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Formatting", Token);
        await using var scope = fixture.Services(owner.Id, organization.Id);
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                CandidatePermissions.Maintain,
                ConsiderationPermissions.Maintain,
                OpeningPermissions.Maintain,
            }
        )
            await permissions.ChangeAsync(owner.Id, new(permission, true, 0), Token);
        var candidate = await scope.GetRequiredService<ICandidatesService>().CreateAsync(Token);
        candidate = await scope
            .GetRequiredService<ICandidatesService>()
            .SaveSourcesAsync(
                candidate.Slug,
                new(new("Original CV: 2 years of .NET. No Java.", ""), candidate.Version),
                Token
            );
        var opening = await scope.GetRequiredService<IOpeningsService>().CreateAsync(Token);
        var considerations = scope.GetRequiredService<IConsiderationsService>();
        var item = await considerations.CreateAsync(new(candidate.Slug, opening.Slug), Token);
        item = await considerations.SaveScreeningNotesAsync(
            item.Slug,
            new("Screening unchanged.", item.Version),
            Token
        );
        await fixture.SetInferenceLimit(organization.Id.ToString("D"), 100, 10000000);
        return (subject, owner.Id, organization, opening, item);
    }

    [Fact]
    public async Task HiringTextFormatting_GenerateAndRefine_LeavesBusinessSourcesUnchangedUntilOrdinarySave()
    {
        using var modelCalls = new ModelCallTransactions(fixture);
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization.Id);
        var formatter = scope.GetRequiredService<IHiringTextFormatting>();
        var input = new TextFormattingRequest(data.Case.Context.CvText);
        var proposal = await formatter.FormatCandidateTextAsync(
            data.Case.Candidate.Slug,
            input,
            Token
        );
        var refined = await formatter.FormatCandidateTextAsync(
            data.Case.Candidate.Slug,
            input with
            {
                Instruction = "Use headings.",
                PreviousMarkdown = proposal.Markdown,
            },
            Token
        );
        modelCalls.AssertNoneOpen();
        Assert.Contains("## Formatted source", refined.Markdown);
        Assert.Contains(input.SourceText, refined.Markdown);
        await using var fresh = fixture.Services(data.Owner, data.Organization.Id);
        var cases = fresh.GetRequiredService<IConsiderationsService>();
        var unchanged = await cases.GetAsync(data.Case.Slug, Token);
        Assert.Equal(data.Case.Version, unchanged.Version);
        Assert.Equal(data.Case.Context, unchanged.Context);
        var candidates = fresh.GetRequiredService<ICandidatesService>();
        var profile = await candidates.GetAsync(data.Case.Candidate.Slug, Token);
        var applied = await candidates.SaveSourcesAsync(
            profile.Slug,
            new(profile.Sources with { CvText = refined.Markdown }, profile.Version),
            Token
        );
        Assert.Equal(refined.Markdown, applied.Sources.CvText);
        Assert.Equal(data.Case.Context, (await cases.GetAsync(data.Case.Slug, Token)).Context);
        var openingBefore = await fresh
            .GetRequiredService<IOpeningsService>()
            .GetAsync(data.Opening.Slug, Token);
        await formatter.FormatOpeningTextAsync(
            data.Opening.Slug,
            new("Backend: .NET OR Java. Cloud optional."),
            Token
        );
        var openingAfter = await fresh
            .GetRequiredService<IOpeningsService>()
            .GetAsync(data.Opening.Slug, Token);
        Assert.Equal(openingBefore.Version, openingAfter.Version);
        Assert.Equal(openingBefore.Draft.Description, openingAfter.Draft.Description);
        Assert.Equal(openingBefore.Draft.BackgroundNotes, openingAfter.Draft.BackgroundNotes);
    }

    [Fact]
    public async Task Unit_TextFormatting_UsesConfiguredProviderModel()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization.Id);
        var before = fixture.InferenceClients.Calls;

        await scope
            .GetRequiredService<IHiringTextFormatting>()
            .FormatOpeningTextAsync(data.Opening.Slug, new("Selected opening text"), Token);

        Assert.Equal(
            "fixture-deployment",
            Assert.Single(fixture.InferenceClients.Models.Skip(before))
        );
    }

    [Fact]
    public async Task HiringTextFormatting_ArchivedOrForeignRecord_RejectsBeforeInference()
    {
        var data = await PrepareAsync();
        var other = await PrepareAsync();
        var before = fixture.InferenceClients.Calls;
        await using var foreign = fixture.Services(other.Owner, other.Organization.Id);
        await Assert.ThrowsAsync<ConsiderationNotFoundException>(() =>
            foreign
                .GetRequiredService<IHiringTextFormatting>()
                .FormatConsiderationTextAsync(data.Case.Slug, new("text"), Token)
        );
        await Assert.ThrowsAsync<OpeningNotFoundException>(() =>
            foreign
                .GetRequiredService<IHiringTextFormatting>()
                .FormatOpeningTextAsync(data.Opening.Slug, new("text"), Token)
        );
        await using var scope = fixture.Services(data.Owner, data.Organization.Id);
        await scope
            .GetRequiredService<IConsiderationsService>()
            .SetArchivedAsync(data.Case.Slug, new(true, data.Case.Version), Token);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            scope
                .GetRequiredService<IHiringTextFormatting>()
                .FormatConsiderationTextAsync(data.Case.Slug, new("text"), Token)
        );
        Assert.Equal(before, fixture.InferenceClients.Calls);
    }

    [Fact]
    public async Task HiringTextFormatting_AllowanceExhausted_RejectsBeforeAnotherProviderCall()
    {
        var data = await PrepareAsync();
        await fixture.SetInferenceLimit(data.Organization.Id.ToString("D"), 1, 10000000);
        await using var scope = fixture.Services(data.Owner, data.Organization.Id);
        var service = scope.GetRequiredService<IHiringTextFormatting>();
        await service.FormatOpeningTextAsync(
            data.Opening.Slug,
            new("Selected opening text"),
            Token
        );
        var calls = fixture.InferenceClients.Calls;
        await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
            service.FormatOpeningTextAsync(data.Opening.Slug, new("Selected opening text"), Token)
        );
        Assert.Equal(calls, fixture.InferenceClients.Calls);
    }

    [Fact]
    public async Task HiringTextFormatting_AccessChangesDuringInference_RechecksBeforeReturningProposal()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization.Id);
        fixture.InferenceClients.BeforeResponse = async token =>
        {
            await using var changed = fixture.Services(data.Owner, data.Organization.Id);
            await changed
                .GetRequiredService<IConsiderationsService>()
                .SetArchivedAsync(data.Case.Slug, new(true, data.Case.Version), token);
        };
        try
        {
            await Assert.ThrowsAsync<HiringConflictException>(() =>
                scope
                    .GetRequiredService<IHiringTextFormatting>()
                    .FormatConsiderationTextAsync(
                        data.Case.Slug,
                        new(data.Case.Context.CvText),
                        Token
                    )
            );
        }
        finally
        {
            fixture.InferenceClients.BeforeResponse = null;
        }
    }

    [Fact]
    public async Task TextFormattingEndpoints_CsrfPermissionsAndInputBounds_RejectBeforeProvider()
    {
        var data = await PrepareAsync();
        using var client = fixture.Client(data.Subject);
        var endpoint =
            $"/api/organizations/{data.Organization.Slug}/hiring/considerations/{data.Case.Slug}/text-formatting";
        var before = fixture.InferenceClients.Calls;
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await client.PostAsJsonAsync(endpoint, new TextFormattingRequest("text"), Token)
            ).StatusCode
        );
        var session = await client.GetFromJsonAsync<Session>("/api/session", Token);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session!.CsrfToken);
        Assert.Equal(
            HttpStatusCode.UnprocessableEntity,
            (
                await client.PostAsJsonAsync(endpoint, new TextFormattingRequest(""), Token)
            ).StatusCode
        );
        await using var scope = fixture.Services(data.Owner, data.Organization.Id);
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(data.Owner, new(ConsiderationPermissions.Maintain, false, 1), Token);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await client.PostAsJsonAsync(endpoint, new TextFormattingRequest("text"), Token)
            ).StatusCode
        );
        Assert.Equal(before, fixture.InferenceClients.Calls);
    }

    private sealed record Session(string CsrfToken);
}
