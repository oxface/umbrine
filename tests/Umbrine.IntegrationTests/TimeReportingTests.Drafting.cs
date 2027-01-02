using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Inference;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class TimeReportingTests
{
    [Fact]
    public async Task DraftAssistant_PrivateAndVersioned_RejectsInvalidAndStaleProposals()
    {
        var subject = Guid.NewGuid().ToString();
        var otherSubject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(subject);
        var other = await fixture.Account(otherSubject);
        await using var access = fixture.Services(owner.Id, null);
        var organization = await access
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Time draft authority", Token);
        await using var admin = fixture.Services(owner.Id, organization.Id);
        var email = await AdmitReviewerAsync(admin, other.Id);
        var person = await LinkPersonAsync(admin, owner.Id, owner.Id, "Riley Employee");
        await LinkPersonAsync(admin, owner.Id, other.Id, "Other Employee");
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner.Id, new(ProjectPermissions.ManageCatalogue, true, 0), Token);
        await grants.ChangeAsync(
            owner.Id,
            new(ProjectPermissions.ManageAssignments, true, 0),
            Token
        );
        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var project = await catalogue.CreateProjectAsync(new("Atlas", null), Token);
        var article = await catalogue.AddArticleAsync(project.Id, new("Testing"), Token);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var month = new DateOnly(today.Year, today.Month, 1);
        var assignments = admin.GetRequiredService<IProjectAssignments>();
        var assignment = await assignments.CreateAssignmentAsync(
            project.Id,
            new(person.Id, "Developer", today.AddDays(-1), null),
            Token
        );

        await using var app = fixture.Application.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
                services.AddSingleton<IInferenceChatClients>(fixture.InferenceClients)
            )
        );
        using var employee = CreateClient(subject);
        using var colleague = CreateClient(otherSubject, email);
        using var unconfigured = fixture.Client(subject);
        await SetCsrfAsync(employee);
        await SetCsrfAsync(colleague);
        await SetCsrfAsync(unconfigured);
        var monthPath =
            $"/api/organizations/{organization.Slug}/time-reporting/months/{month:yyyy-MM-dd}";
        var path = $"{monthPath}/assistant";

        using var unavailable = await unconfigured.PostAsJsonAsync(
            $"{path}/turns",
            new DraftTimeEntries("I tested on Atlas for two hours today.", null, false),
            Token
        );
        Assert.Equal(HttpStatusCode.ServiceUnavailable, unavailable.StatusCode);

        Assert.False(
            (
                await ReadAsync<TimeEntryDraftWorkspace>(await employee.GetAsync(path, Token))
            ).IsConfigured
        );
        using var unfunded = await employee.PostAsJsonAsync(
            $"{path}/turns",
            new DraftTimeEntries("I tested on Atlas for two hours today.", null, false),
            Token
        );
        Assert.Equal(HttpStatusCode.TooManyRequests, unfunded.StatusCode);
        var manual = await ReadAsync<TimeEntry>(
            await employee.PostAsJsonAsync(
                $"{monthPath}/entries",
                new CreateTimeEntry(today, project.Id, article.Id, 0.25m, false),
                Token
            )
        );
        Assert.Equal(WorkEntryStatus.Draft, manual.Status);

        await fixture.SetInferenceLimit(organization.Id.ToString("D"), 1000, 100000000);
        using var invalid = await employee.PostAsJsonAsync(
            $"{path}/turns",
            new DraftTimeEntries("invalid fixture", null, false),
            Token
        );
        Assert.Equal(HttpStatusCode.ServiceUnavailable, invalid.StatusCode);

        using var modelCalls = new ModelCallTransactions(fixture);
        var workspace = await ReadAsync<TimeEntryDraftWorkspace>(
            await employee.PostAsJsonAsync(
                $"{path}/turns",
                new DraftTimeEntries(
                    "Private notes. I tested on Atlas for two hours today.",
                    null,
                    false
                ),
                Token
            )
        );
        Assert.True(workspace.IsConfigured);
        var conversation = Assert.IsType<TimeEntryDraftConversation>(workspace.Conversation);
        await fixture.SetInferenceLimit(organization.Id.ToString("D"), 0, 0);
        var disabled = await ReadAsync<TimeEntryDraftWorkspace>(
            await employee.GetAsync(path, Token)
        );
        Assert.False(disabled.IsConfigured);
        Assert.Equal(conversation.Version, disabled.Conversation!.Version);
        await fixture.SetInferenceLimit(organization.Id.ToString("D"), 1000, 100000000);
        var proposal = Assert.IsType<TimeEntryDraftPreview>(conversation.Proposal);
        Assert.Equal(2m, Assert.Single(proposal.Entries).Hours);

        var otherWorkspace = await ReadAsync<TimeEntryDraftWorkspace>(
            await colleague.GetAsync(path, Token)
        );
        Assert.Null(otherWorkspace.Conversation);
        using var otherApply = await colleague.PostAsJsonAsync(
            $"{path}/apply",
            new ApplyTimeEntryDraft(conversation.Version, [0]),
            Token
        );
        Assert.Equal(HttpStatusCode.Conflict, otherApply.StatusCode);
        using var invalidSelection = await employee.PostAsJsonAsync(
            $"{path}/apply",
            new ApplyTimeEntryDraft(conversation.Version, [0, 1]),
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalidSelection.StatusCode);

        var refined = await ReadAsync<TimeEntryDraftWorkspace>(
            await employee.PostAsJsonAsync(
                $"{path}/turns",
                new DraftTimeEntries("Change Atlas to 90 minutes.", conversation.Version, false),
                Token
            )
        );
        var revised = Assert.IsType<TimeEntryDraftConversation>(refined.Conversation);
        Assert.Equal(2, revised.Turns.Count);
        modelCalls.AssertNoneOpen();
        Assert.Equal(
            1.5m,
            Assert.Single(Assert.IsType<TimeEntryDraftPreview>(revised.Proposal).Entries).Hours
        );
        using var earlierVersion = await employee.PostAsJsonAsync(
            $"{path}/apply",
            new ApplyTimeEntryDraft(conversation.Version, [0]),
            Token
        );
        Assert.Equal(HttpStatusCode.Conflict, earlierVersion.StatusCode);

        await assignments.EndAssignmentAsync(
            project.Id,
            assignment.Id,
            new(today.AddDays(-1)),
            Token
        );
        var reloaded = await ReadAsync<TimeEntryDraftWorkspace>(
            await employee.GetAsync(path, Token)
        );
        var changed = Assert.IsType<TimeEntryDraftConversation>(reloaded.Conversation);
        Assert.True(changed.IsStale);
        Assert.Null(changed.Proposal);
        Assert.All(changed.Turns, turn => Assert.Null(turn.Proposal));
        using var staleApply = await employee.PostAsJsonAsync(
            $"{path}/apply",
            new ApplyTimeEntryDraft(revised.Version, [0]),
            Token
        );
        Assert.Equal(HttpStatusCode.Conflict, staleApply.StatusCode);
        var monthAfter = await ReadAsync<TimeReportingMonth>(
            await employee.GetAsync(monthPath, Token)
        );
        Assert.Equal(manual.Id, Assert.Single(monthAfter.Entries).Id);

        using var staleDiscard = await employee.PostAsJsonAsync(
            $"{path}/discard",
            new DiscardTimeEntryDraft(conversation.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.Conflict, staleDiscard.StatusCode);
        var discarded = await ReadAsync<TimeEntryDraftWorkspace>(
            await employee.PostAsJsonAsync(
                $"{path}/discard",
                new DiscardTimeEntryDraft(revised.Version),
                Token
            )
        );
        var stored = await ReadAsync<TimeEntryDraftWorkspace>(await employee.GetAsync(path, Token));
        Assert.Equal(revised.Version + 1, discarded.Conversation!.Version);
        Assert.Equal(discarded.Conversation.Version, stored.Conversation!.Version);
        using var discardedAgain = await employee.PostAsJsonAsync(
            $"{path}/discard",
            new DiscardTimeEntryDraft(stored.Conversation.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.Conflict, discardedAgain.StatusCode);

        HttpClient CreateClient(string actor, string? verifiedEmail = null)
        {
            var client = app.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    BaseAddress = new Uri("https://localhost"),
                    AllowAutoRedirect = false,
                }
            );
            client.DefaultRequestHeaders.Add("Test-Subject", actor);
            if (verifiedEmail is not null)
            {
                client.DefaultRequestHeaders.Add("Test-Email", verifiedEmail);
                client.DefaultRequestHeaders.Add("Test-Email-Verified", "true");
            }

            return client;
        }
    }
}
