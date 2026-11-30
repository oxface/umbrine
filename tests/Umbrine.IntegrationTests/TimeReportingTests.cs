using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed partial class TimeReportingTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(null)]
    [InlineData("  Verified service dashboards and rollback readiness.  ")]
    public async Task TimeReporting_SubmissionWithOrWithoutWorkNote_PreservesScopeAndDecisionHistory(
        string? workNote
    )
    {
        var ownerSubject = Guid.NewGuid().ToString();
        var reviewerSubject = Guid.NewGuid().ToString();
        var substituteSubject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(ownerSubject);
        var reviewer = await fixture.Account(reviewerSubject);
        var substitute = await fixture.Account(substituteSubject);
        await using var global = fixture.Services(owner.Id, null);
        var access = global.GetRequiredService<IOrganizationAccess>();
        var organization = await access.CreateAsync("Time Reporting team", Token);
        var otherOrganization = await access.CreateAsync("Separate Time Reporting team", Token);
        await using var admin = fixture.Services(owner.Id, organization.Id);
        await using var otherAdmin = fixture.Services(owner.Id, otherOrganization.Id);
        var reviewEmail = await AdmitReviewerAsync(admin, reviewer.Id);
        var substituteEmail = await AdmitReviewerAsync(admin, substitute.Id);

        using var employeeClient = fixture.Client(ownerSubject);
        using var reviewerClient = fixture.Client(reviewerSubject, reviewEmail);
        using var substituteClient = fixture.Client(substituteSubject, substituteEmail);
        await SetCsrfAsync(employeeClient);
        await SetCsrfAsync(reviewerClient);
        await SetCsrfAsync(substituteClient);

        var path = $"/api/organizations/{organization.Slug}/time-reporting";
        var reviewMonth = (
            await employeeClient.GetFromJsonAsync<TimeReportingMonth>(
                $"{path}/months/current",
                Token
            )
        )!;
        Assert.Null(reviewMonth.PersonId);
        Assert.False(reviewMonth.IsReviewer);
        Assert.Empty(reviewMonth.Entries);

        var month = reviewMonth.Month.AddMonths(-1);
        var workDate = month.AddDays(7);
        var monthPath = $"{path}/months/{month:yyyy-MM-dd}";
        var reviewPath = $"{path}/reviews/{month:yyyy-MM-dd}";
        var employee = await LinkPersonAsync(admin, owner.Id, owner.Id, "Riley Employee");
        var reviewerPerson = await LinkPersonAsync(admin, owner.Id, reviewer.Id, "Morgan Reviewer");
        var substitutePerson = await LinkPersonAsync(
            admin,
            owner.Id,
            substitute.Id,
            "Casey Substitute"
        );
        await LinkPersonAsync(otherAdmin, owner.Id, owner.Id, "Riley at other organization");
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                ProjectPermissions.ManageCatalogue,
                ProjectPermissions.ManageAssignments,
            }
        )
            await grants.ChangeAsync(owner.Id, new(permission, true, 0), Token);

        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var assignments = admin.GetRequiredService<IProjectAssignments>();
        var atlas = await catalogue.CreateProjectAsync(new("Atlas", null), Token);
        var boreal = await catalogue.CreateProjectAsync(new("Boreal", null), Token);
        var atlasArticle = await catalogue.AddArticleAsync(atlas.Id, new("Development"), Token);
        var borealArticle = await catalogue.AddArticleAsync(boreal.Id, new("Testing"), Token);
        await catalogue.ConfigureTimeReportReviewerAsync(
            atlas.Id,
            new(reviewerPerson.Id, null, substitutePerson.Id),
            Token
        );
        await assignments.CreateAssignmentAsync(
            atlas.Id,
            new(employee.Id, "Developer", workDate, null),
            Token
        );
        var borealAssignment = await assignments.CreateAssignmentAsync(
            boreal.Id,
            new(employee.Id, "Tester", month, null),
            Token
        );

        var options = await employeeClient.GetFromJsonAsync<TimeReportingProject[]>(
            $"{path}/work-options/{workDate:yyyy-MM-dd}",
            Token
        );
        Assert.Equal(new[] { atlas.Id, boreal.Id }, options!.Select(project => project.Id));
        var atlasRoute = Assert.Single(options!, project => project.Id == atlas.Id).ReviewRoute;
        Assert.Equal(new TimeEntryReviewRoute("Morgan Reviewer", "Casey Substitute"), atlasRoute);
        var earlyOptions = await employeeClient.GetFromJsonAsync<TimeReportingProject[]>(
            $"{path}/work-options/{workDate.AddDays(-1):yyyy-MM-dd}",
            Token
        );
        Assert.DoesNotContain(earlyOptions!, project => project.Id == atlas.Id);

        var wrongArticle = new CreateTimeEntry(workDate, atlas.Id, borealArticle.Id, 4, false);
        using var refusedAttribution = await employeeClient.PostAsJsonAsync(
            $"{monthPath}/entries",
            wrongArticle,
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, refusedAttribution.StatusCode);

        var input = wrongArticle with { ArticleId = atlasArticle.Id, WorkNote = workNote };
        var expectedNote = workNote?.Trim();
        var mistakenDraft = await ReadAsync<TimeEntry>(
            await employeeClient.PostAsJsonAsync($"{monthPath}/entries", input, Token)
        );
        var draft = await ReadAsync<TimeEntry>(
            await employeeClient.PostAsJsonAsync($"{monthPath}/entries", input, Token)
        );
        using var discarded = await employeeClient.DeleteAsync(
            $"{monthPath}/entries/{mistakenDraft.Id:D}?expectedVersion={mistakenDraft.Version}",
            Token
        );
        Assert.Equal(HttpStatusCode.NoContent, discarded.StatusCode);
        var ownDraft = Assert.Single(
            (await employeeClient.GetFromJsonAsync<TimeReportingMonth>(monthPath, Token))!.Entries
        );
        Assert.Equal(draft.Id, ownDraft.Id);
        Assert.Equal(expectedNote, Assert.Single(ownDraft.History).WorkNote);
        Assert.Equal(atlasRoute, ownDraft.ReviewRoute);

        var ineligibleAtSubmission = await ReadAsync<TimeEntry>(
            await employeeClient.PostAsJsonAsync(
                $"{monthPath}/entries",
                input with
                {
                    ProjectId = boreal.Id,
                    ArticleId = borealArticle.Id,
                },
                Token
            )
        );
        await assignments.EndAssignmentAsync(
            boreal.Id,
            borealAssignment.Id,
            new(workDate.AddDays(-1)),
            Token
        );

        Assert.Empty((await reviewerClient.GetFromJsonAsync<TimeEntry[]>(reviewPath, Token))!);
        Assert.Empty(await ReportingNoticesAsync(reviewerClient, organization.Slug));
        using var unseenDraft = await reviewerClient.PostAsJsonAsync(
            $"{path}/reviews/{draft.Id:D}/approve",
            new ApproveTimeEntry(draft.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, unseenDraft.StatusCode);

        using var rejectedBatch = await employeeClient.PostAsJsonAsync(
            $"{monthPath}/submit",
            new TimeEntryBatch([
                new(draft.Id, draft.Version),
                new(ineligibleAtSubmission.Id, ineligibleAtSubmission.Version),
            ]),
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, rejectedBatch.StatusCode);
        Assert.Empty((await reviewerClient.GetFromJsonAsync<TimeEntry[]>(reviewPath, Token))!);

        var submitted = Assert.Single(
            await ReadAsync<TimeEntry[]>(
                await employeeClient.PostAsJsonAsync(
                    $"{monthPath}/submit",
                    new TimeEntryBatch([new(draft.Id, draft.Version)]),
                    Token
                )
            )
        );
        Assert.Equal(WorkEntryStatus.Submitted, submitted.Status);
        Assert.Equal(1 + draft.Version, submitted.Version);
        Assert.Equal(expectedNote, submitted.History[^1].WorkNote);
        var pendingReview = Assert.Single(
            (await reviewerClient.GetFromJsonAsync<TimeEntry[]>(reviewPath, Token))!
        );
        Assert.Equal(draft.Id, pendingReview.Id);
        Assert.Equal("Riley Employee", pendingReview.PersonName);
        Assert.Null(pendingReview.ReviewRoute);
        var firstSubmission = Assert.Single(pendingReview.History);
        Assert.Equal(WorkEntryAction.Submitted, firstSubmission.Action);
        Assert.Equal(expectedNote, firstSubmission.WorkNote);
        var substituteReview = Assert.Single(
            (await substituteClient.GetFromJsonAsync<TimeEntry[]>(reviewPath, Token))!
        );
        Assert.Equal(draft.Id, substituteReview.Id);
        Assert.Equal(expectedNote, Assert.Single(substituteReview.History).WorkNote);
        Assert.True(
            (
                await substituteClient.GetFromJsonAsync<TimeReportingMonth>(monthPath, Token)
            )!.IsReviewer
        );

        var reviewerNotice = Assert.Single(
            await ReportingNoticesAsync(reviewerClient, organization.Slug)
        );
        Assert.Equal("time.review", reviewerNotice.Key.Kind);
        Assert.Equal(
            $"/reviews?tab=entries&month={month:yyyy-MM-dd}&project={atlas.Id:D}",
            reviewerNotice.Path
        );
        Assert.Equal(
            reviewerNotice.Key,
            Assert.Single(await ReportingNoticesAsync(substituteClient, organization.Slug)).Key
        );
        Assert.Empty(await ReportingNoticesAsync(employeeClient, organization.Slug));

        using var notDesignated = await employeeClient.PostAsJsonAsync(
            $"{path}/reviews/{draft.Id:D}/approve",
            new ApproveTimeEntry(submitted.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, notDesignated.StatusCode);
        using var crossTenant = await employeeClient.PutAsJsonAsync(
            $"/api/organizations/{otherOrganization.Slug}/time-reporting/months/{month:yyyy-MM-dd}/entries/{draft.Id:D}",
            new ReviseTimeEntry(workDate, atlas.Id, atlasArticle.Id, 4, false, submitted.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, crossTenant.StatusCode);

        var approved = await ReadAsync<TimeEntry>(
            await substituteClient.PostAsJsonAsync(
                $"{path}/reviews/{draft.Id:D}/approve",
                new ApproveTimeEntry(submitted.Version),
                Token
            )
        );
        Assert.Equal(WorkEntryStatus.Approved, approved.Status);
        Assert.Empty(await ReportingNoticesAsync(reviewerClient, organization.Slug));
        Assert.Contains(
            await ReportingNoticesAsync(employeeClient, organization.Slug),
            item => item.Key.Kind == "time.approved"
        );

        using var staleReturn = await reviewerClient.PostAsJsonAsync(
            $"{path}/reviews/{draft.Id:D}/return",
            new ReturnTimeEntry("Correct hours", submitted.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.Conflict, staleReturn.StatusCode);
        var returned = await ReadAsync<TimeEntry>(
            await reviewerClient.PostAsJsonAsync(
                $"{path}/reviews/{draft.Id:D}/return",
                new ReturnTimeEntry("Correct hours", approved.Version),
                Token
            )
        );
        Assert.Equal(WorkEntryStatus.Returned, returned.Status);
        Assert.Equal(expectedNote, returned.History[0].WorkNote);
        Assert.Empty((await reviewerClient.GetFromJsonAsync<TimeEntry[]>(reviewPath, Token))!);

        Assert.Equal(
            "time.returned",
            Assert.Single(await ReportingNoticesAsync(employeeClient, organization.Slug)).Key.Kind
        );

        const string clarification = "Adjusted the entry to exclude the break.";
        var revised = await ReadAsync<TimeEntry>(
            await employeeClient.PutAsJsonAsync(
                $"{monthPath}/entries/{draft.Id:D}",
                new ReviseTimeEntry(
                    workDate,
                    atlas.Id,
                    atlasArticle.Id,
                    3,
                    false,
                    returned.Version,
                    clarification
                ),
                Token
            )
        );
        var resubmitted = Assert.Single(
            await ReadAsync<TimeEntry[]>(
                await employeeClient.PostAsJsonAsync(
                    $"{monthPath}/submit",
                    new TimeEntryBatch([new(revised.Id, revised.Version)]),
                    Token
                )
            )
        );
        Assert.Equal(WorkEntryStatus.Submitted, resubmitted.Status);
        Assert.Equal(3, resubmitted.Hours);
        Assert.Equal(expectedNote, resubmitted.History[1].WorkNote);
        Assert.Null(resubmitted.History[^1].WorkNote);
        Assert.Equal(clarification, resubmitted.History[^1].Clarification);
        Assert.Contains(
            resubmitted.History,
            item =>
                item.Action == WorkEntryAction.Approved
                && item.Hours == 4
                && item.ActorUserId == substitute.Id
        );
        Assert.Contains(
            resubmitted.History,
            item => item.Action == WorkEntryAction.Returned && item.ReturnReason == "Correct hours"
        );

        await Assert.ThrowsAsync<ProjectReviewerConflictException>(() =>
            catalogue.ConfigureTimeReportReviewerAsync(
                atlas.Id,
                new(reviewerPerson.Id, reviewerPerson.Id),
                Token
            )
        );
        await catalogue.ConfigureTimeReportReviewerAsync(
            atlas.Id,
            new(reviewerPerson.Id, reviewerPerson.Id, null, substitutePerson.Id),
            Token
        );
        Assert.Empty((await substituteClient.GetFromJsonAsync<TimeEntry[]>(reviewPath, Token))!);
        Assert.False(
            (
                await substituteClient.GetFromJsonAsync<TimeReportingMonth>(monthPath, Token)
            )!.IsReviewer
        );
        using var removedSubstitute = await substituteClient.PostAsJsonAsync(
            $"{path}/reviews/{draft.Id:D}/approve",
            new ApproveTimeEntry(resubmitted.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, removedSubstitute.StatusCode);
        var reviewedAgain = Assert.Single(
            (await reviewerClient.GetFromJsonAsync<TimeEntry[]>(reviewPath, Token))!
        );
        Assert.Equal(draft.Id, reviewedAgain.Id);
        Assert.Equal(expectedNote, reviewedAgain.History[0].WorkNote);
        Assert.Contains(reviewedAgain.History, item => item.ReturnReason == "Correct hours");
        Assert.Equal(clarification, reviewedAgain.History[^1].Clarification);
        Assert.DoesNotContain(
            reviewedAgain.History,
            item => item.Action is WorkEntryAction.DraftSaved or WorkEntryAction.ClarificationSaved
        );

        await catalogue.ConfigureTimeReportReviewerAsync(
            atlas.Id,
            new(reviewerPerson.Id, reviewerPerson.Id, substitutePerson.Id),
            Token
        );
        var organizationAccess = admin.GetRequiredService<IOrganizationAccess>();
        var membership = (await organizationAccess.ListMembersAsync(Token)).Single(member =>
            member.UserId == reviewer.Id
        );
        await organizationAccess.SuspendMembershipAsync(reviewer.Id, membership.Version, Token);

        var provisionalDraft = await ReadAsync<TimeEntry>(
            await employeeClient.PostAsJsonAsync(
                $"{monthPath}/entries",
                input with
                {
                    IsProvisional = true,
                },
                Token
            )
        );
        var provisionalSubmitted = Assert.Single(
            await ReadAsync<TimeEntry[]>(
                await employeeClient.PostAsJsonAsync(
                    $"{monthPath}/submit",
                    new TimeEntryBatch([new(provisionalDraft.Id, provisionalDraft.Version)]),
                    Token
                )
            )
        );
        var substituteMembership = (await organizationAccess.ListMembersAsync(Token)).Single(
            member => member.UserId == substitute.Id
        );
        await organizationAccess.SuspendMembershipAsync(
            substitute.Id,
            substituteMembership.Version,
            Token
        );
        var suspendedSubstitute = (await organizationAccess.ListMembersAsync(Token)).Single(
            member => member.UserId == substitute.Id
        );
        await organizationAccess.ReadmitMembershipAsync(
            substitute.Id,
            new(suspendedSubstitute.Version, "Returning to the project"),
            Token
        );
        Assert.Empty((await substituteClient.GetFromJsonAsync<TimeEntry[]>(reviewPath, Token))!);
        var reviewerSettings = await catalogue.GetTimeReportReviewerAsync(atlas.Id, Token);
        Assert.Equal(reviewerPerson.Id, reviewerSettings.PersonId);
        Assert.NotNull(reviewerSettings.SubstituteReadmissionToApprove);
        var reapproveSubstitute = new ConfigureProjectTimeReportReviewer(
            reviewerPerson.Id,
            reviewerPerson.Id,
            substitutePerson.Id,
            substitutePerson.Id,
            ConfirmSubstituteReadmissionId: reviewerSettings.SubstituteReadmissionToApprove
        );
        await Assert.ThrowsAsync<ProjectReviewerConflictException>(() =>
            catalogue.ConfigureTimeReportReviewerAsync(
                atlas.Id,
                reapproveSubstitute with
                {
                    ConfirmSubstituteReadmissionId = Guid.NewGuid(),
                },
                Token
            )
        );
        await Assert.ThrowsAsync<ProjectNotFoundException>(() =>
            catalogue.ConfigureTimeReportReviewerAsync(
                boreal.Id,
                new(reviewerPerson.Id, null),
                Token
            )
        );
        await catalogue.ConfigureTimeReportReviewerAsync(atlas.Id, reapproveSubstitute, Token);
        var substituteOnly = (
            await employeeClient.GetFromJsonAsync<TimeReportingMonth>(monthPath, Token)
        )!.Entries.Single(entry => entry.Id == provisionalDraft.Id);
        Assert.Equal(
            new TimeEntryReviewRoute(null, "Casey Substitute"),
            substituteOnly.ReviewRoute
        );
        var provisionalApproved = await ReadAsync<TimeEntry>(
            await substituteClient.PostAsJsonAsync(
                $"{path}/reviews/{provisionalDraft.Id:D}/approve",
                new ApproveTimeEntry(provisionalSubmitted.Version),
                Token
            )
        );
        var provisionalConfirmed = Assert.Single(
            await ReadAsync<TimeEntry[]>(
                await employeeClient.PostAsJsonAsync(
                    $"{monthPath}/confirm",
                    new TimeEntryBatch([new(provisionalDraft.Id, provisionalApproved.Version)]),
                    Token
                )
            )
        );
        Assert.True(provisionalConfirmed.IsProvisional);
        Assert.NotNull(provisionalConfirmed.ConfirmedAt);
        Assert.Equal(WorkEntryStatus.Approved, provisionalConfirmed.Status);
        Assert.Equal(WorkEntryAction.ProvisionalConfirmed, provisionalConfirmed.History[^1].Action);
    }

    private async Task<string> AdmitReviewerAsync(IServiceProvider admin, Guid userId)
    {
        var email = $"{Guid.NewGuid():N}@example.test";
        var invitation = await admin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, Token);
        await using var invited = fixture.Services(userId, null, email);
        await invited
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invitation.Token, Token);
        return email;
    }

    private static async Task<PersonDetail> LinkPersonAsync(
        IServiceProvider administration,
        Guid owner,
        Guid user,
        string name
    )
    {
        var grants = administration.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                PersonnelPermissions.Manage,
                PersonnelPermissions.LinkAccounts,
            }
        )
        {
            if (!(await grants.ListMineAsync(Token)).Contains(permission))
                await grants.ChangeAsync(owner, new(permission, true, 0), Token);
        }

        var people = administration.GetRequiredService<IPeople>();
        var person = await people.CreateAsync(new(name, null), Token);
        person = await people.ApplyAsync(person.Slug, person.Version, Token);
        return await people.LinkAccountAsync(person.Slug, new(user, person.Version), Token);
    }

    private static async Task SetCsrfAsync(HttpClient client)
    {
        var session = (
            await client.GetFromJsonAsync<TestTimeReportingSession>("/api/session", Token)
        )!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        using (response)
        {
            Assert.True(
                response.IsSuccessStatusCode,
                await response.Content.ReadAsStringAsync(Token)
            );
            return (await response.Content.ReadFromJsonAsync<T>(Token))!;
        }
    }

    private sealed record TestTimeReportingSession(string CsrfToken);

    private static async Task<WorkflowNotice[]> ReportingNoticesAsync(
        HttpClient client,
        string slug
    )
    {
        var feed = (
            await client.GetFromJsonAsync<PagedResult<ReportingFeedItem>>(
                $"/api/organizations/{slug}/employee/notifications",
                Token
            )
        )!;
        return feed
            .Items.Select(item => item.Workflow?.Notice)
            .OfType<WorkflowNotice>()
            .Where(item => item.Key.Kind.StartsWith("time.", StringComparison.Ordinal))
            .ToArray();
    }

    private sealed record ReportingFeedItem(ReportingFeedNotice? Workflow);

    private sealed record ReportingFeedNotice(WorkflowNotice Notice);
}
