using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class TimeReportingTests
{
    [Fact]
    public async Task Unit_RelinkToDifferentNeverReadmittedAccount_RequiresProjectsReapproval()
    {
        await using var scenario = await DesignatedRelinkScenarioAsync("Relinked designations");
        var replacementSubject = Guid.NewGuid().ToString();
        var substituteReplacementSubject = Guid.NewGuid().ToString();
        var replacement = await fixture.Account(replacementSubject);
        var substituteReplacement = await fixture.Account(substituteReplacementSubject);
        var replacementEmail = await AdmitReviewerAsync(scenario.Admin, replacement.Id);
        var substituteReplacementEmail = await AdmitReviewerAsync(
            scenario.Admin,
            substituteReplacement.Id
        );
        using var replacementClient = fixture.Client(replacementSubject, replacementEmail);
        using var substituteReplacementClient = fixture.Client(
            substituteReplacementSubject,
            substituteReplacementEmail
        );
        await SetCsrfAsync(replacementClient);
        await SetCsrfAsync(substituteReplacementClient);

        var people = scenario.Admin.GetRequiredService<IPeople>();
        await RelinkAsync(people, scenario.Reviewer, replacement.Id);
        await RelinkAsync(people, scenario.Substitute, substituteReplacement.Id);

        // Neither replacement account inherits the designations of the original accounts.
        Assert.Empty(
            (await replacementClient.GetFromJsonAsync<TimeEntry[]>(scenario.ReviewPath, Token))!
        );
        Assert.Empty(
            (
                await substituteReplacementClient.GetFromJsonAsync<TimeEntry[]>(
                    scenario.ReviewPath,
                    Token
                )
            )!
        );
        Assert.Empty(
            (
                await replacementClient.GetFromJsonAsync<ReportedOvertimeRequest[]>(
                    scenario.ApprovalsPath,
                    Token
                )
            )!
        );
        using var approval = await replacementClient.PostAsJsonAsync(
            $"{scenario.ReportingPath}/reviews/{scenario.Entry.Id:D}/approve",
            new ApproveTimeEntry(scenario.Entry.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, approval.StatusCode);
        using var returned = await replacementClient.PostAsJsonAsync(
            $"{scenario.ReportingPath}/reviews/{scenario.Entry.Id:D}/return",
            new ReturnTimeEntry("Correct hours", scenario.Entry.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, returned.StatusCode);
        using var substituteApproval = await substituteReplacementClient.PostAsJsonAsync(
            $"{scenario.ReportingPath}/reviews/{scenario.Entry.Id:D}/approve",
            new ApproveTimeEntry(scenario.Entry.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, substituteApproval.StatusCode);
        using var decision = await replacementClient.PostAsJsonAsync(
            $"{scenario.OvertimePath}/requests/{scenario.Plan.Id:D}/decision",
            new DecideOvertime(OvertimeStatus.Approved, scenario.Plan.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, decision.StatusCode);
        var effective = await scenario
            .Admin.GetRequiredService<IProjectTimeReportingDirectory>()
            .ListReviewersAsync([scenario.Project.Id], Token);
        Assert.Equal(new ProjectTimeReportReviewer(null), effective[scenario.Project.Id]);

        // Catalogue managers see the replacement admission and must confirm it explicitly.
        var members = scenario.Admin.GetRequiredService<IOrganizationMemberDirectory>();
        var replacementAdmission = (await members.FindAsync(replacement.Id, Token))!.AdmissionId;
        var substituteAdmission = (
            await members.FindAsync(substituteReplacement.Id, Token)
        )!.AdmissionId;
        var reviewers = await scenario.Catalogue.GetTimeReportReviewerAsync(
            scenario.Project.Id,
            Token
        );
        Assert.NotNull(reviewers.PrimaryAdmissionToApprove);
        Assert.Equal(replacementAdmission, reviewers.PrimaryAdmissionToApprove);
        Assert.Equal(substituteAdmission, reviewers.SubstituteAdmissionToApprove);
        var overtimeApprover = await scenario.Catalogue.GetOvertimeApproverAsync(
            scenario.Project.Id,
            Token
        );
        Assert.Equal(replacementAdmission, overtimeApprover.AdmissionToApprove);

        await scenario.Catalogue.ConfigureTimeReportReviewerAsync(
            scenario.Project.Id,
            new(
                scenario.Reviewer.Id,
                scenario.Reviewer.Id,
                scenario.Substitute.Id,
                scenario.Substitute.Id,
                reviewers.PrimaryAdmissionToApprove,
                reviewers.SubstituteAdmissionToApprove
            ),
            Token
        );
        await scenario.Catalogue.ConfigureOvertimeApproverAsync(
            scenario.Project.Id,
            new(scenario.Reviewer.Id, scenario.Reviewer.Id, overtimeApprover.AdmissionToApprove),
            Token
        );

        Assert.Equal(
            scenario.Entry.Id,
            Assert
                .Single(
                    (
                        await substituteReplacementClient.GetFromJsonAsync<TimeEntry[]>(
                            scenario.ReviewPath,
                            Token
                        )
                    )!
                )
                .Id
        );
        var approved = await ReadAsync<TimeEntry>(
            await replacementClient.PostAsJsonAsync(
                $"{scenario.ReportingPath}/reviews/{scenario.Entry.Id:D}/approve",
                new ApproveTimeEntry(scenario.Entry.Version),
                Token
            )
        );
        Assert.Equal(WorkEntryStatus.Approved, approved.Status);
        var decided = await ReadAsync<ReportedOvertimeRequest>(
            await replacementClient.PostAsJsonAsync(
                $"{scenario.OvertimePath}/requests/{scenario.Plan.Id:D}/decision",
                new DecideOvertime(OvertimeStatus.Approved, scenario.Plan.Version),
                Token
            )
        );
        Assert.Equal(OvertimeStatus.Approved, decided.Status);
    }

    [Fact]
    public async Task Unit_RelinkToSameAccount_KeepsDesignationsEffective()
    {
        await using var scenario = await DesignatedRelinkScenarioAsync("Same account relink");
        var people = scenario.Admin.GetRequiredService<IPeople>();
        await RelinkAsync(people, scenario.Reviewer, scenario.ReviewerAccountId);

        var reviewers = await scenario.Catalogue.GetTimeReportReviewerAsync(
            scenario.Project.Id,
            Token
        );
        Assert.Null(reviewers.PrimaryAdmissionToApprove);
        Assert.Null(
            (
                await scenario.Catalogue.GetOvertimeApproverAsync(scenario.Project.Id, Token)
            ).AdmissionToApprove
        );
        Assert.Equal(
            scenario.Plan.Id,
            Assert
                .Single(
                    (
                        await scenario.ReviewerClient.GetFromJsonAsync<ReportedOvertimeRequest[]>(
                            scenario.ApprovalsPath,
                            Token
                        )
                    )!
                )
                .Id
        );
        var approved = await ReadAsync<TimeEntry>(
            await scenario.ReviewerClient.PostAsJsonAsync(
                $"{scenario.ReportingPath}/reviews/{scenario.Entry.Id:D}/approve",
                new ApproveTimeEntry(scenario.Entry.Version),
                Token
            )
        );
        Assert.Equal(WorkEntryStatus.Approved, approved.Status);
        var decided = await ReadAsync<ReportedOvertimeRequest>(
            await scenario.ReviewerClient.PostAsJsonAsync(
                $"{scenario.OvertimePath}/requests/{scenario.Plan.Id:D}/decision",
                new DecideOvertime(OvertimeStatus.Approved, scenario.Plan.Version),
                Token
            )
        );
        Assert.Equal(OvertimeStatus.Approved, decided.Status);
    }

    private static async Task RelinkAsync(IPeople people, PersonDetail person, Guid userId)
    {
        var current = await people.GetAsync(person.Slug, Token);
        var unlinked = await people.UnlinkAccountAsync(
            person.Slug,
            new("Correct the account link", current.Version),
            Token
        );
        await people.LinkAccountAsync(person.Slug, new(userId, unlinked.Version), Token);
    }

    private async Task<DesignatedRelinkScenario> DesignatedRelinkScenarioAsync(string name)
    {
        var ownerSubject = Guid.NewGuid().ToString();
        var reviewerSubject = Guid.NewGuid().ToString();
        var substituteSubject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(ownerSubject);
        var reviewer = await fixture.Account(reviewerSubject);
        var substitute = await fixture.Account(substituteSubject);
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync(name, Token);
        var admin = fixture.Services(owner.Id, organization.Id);
        var reviewerEmail = await AdmitReviewerAsync(admin, reviewer.Id);
        await AdmitReviewerAsync(admin, substitute.Id);
        var employee = await LinkPersonAsync(admin, owner.Id, owner.Id, "Riley Employee");
        var reviewerPerson = await LinkPersonAsync(admin, owner.Id, reviewer.Id, "Morgan Reviewer");
        var substitutePerson = await LinkPersonAsync(
            admin,
            owner.Id,
            substitute.Id,
            "Casey Substitute"
        );
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                ProjectPermissions.ManageCatalogue,
                ProjectPermissions.ManageAssignments,
            }
        )
            await grants.ChangeAsync(owner.Id, new(permission, true, 0), Token);

        var employeeClient = fixture.Client(ownerSubject);
        var reviewerClient = fixture.Client(reviewerSubject, reviewerEmail);
        await SetCsrfAsync(employeeClient);
        await SetCsrfAsync(reviewerClient);
        var reporting = $"/api/organizations/{organization.Slug}/time-reporting";
        var current = (
            await employeeClient.GetFromJsonAsync<TimeReportingMonth>(
                $"{reporting}/months/current",
                Token
            )
        )!.Month;
        var month = current.AddMonths(-1);
        var planDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7);
        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var project = await catalogue.CreateProjectAsync(new("Atlas", null), Token);
        var article = await catalogue.AddArticleAsync(project.Id, new("Development"), Token);
        await catalogue.ConfigureTimeReportReviewerAsync(
            project.Id,
            new(reviewerPerson.Id, null, substitutePerson.Id),
            Token
        );
        await catalogue.ConfigureOvertimeApproverAsync(
            project.Id,
            new(reviewerPerson.Id, null),
            Token
        );
        await admin
            .GetRequiredService<IProjectAssignments>()
            .CreateAssignmentAsync(project.Id, new(employee.Id, "Developer", month, null), Token);

        var monthPath = $"{reporting}/months/{month:yyyy-MM-dd}";
        var draft = await ReadAsync<TimeEntry>(
            await employeeClient.PostAsJsonAsync(
                $"{monthPath}/entries",
                new CreateTimeEntry(month.AddDays(7), project.Id, article.Id, 8, false),
                Token
            )
        );
        var entry = Assert.Single(
            await ReadAsync<TimeEntry[]>(
                await employeeClient.PostAsJsonAsync(
                    $"{monthPath}/submit",
                    new TimeEntryBatch([new(draft.Id, draft.Version)]),
                    Token
                )
            )
        );
        var overtime = $"{reporting}/overtime";
        var plan = await ReadAsync<ReportedOvertimeRequest>(
            await employeeClient.PutAsJsonAsync(
                $"{overtime}/advance-requests/{Guid.NewGuid()}",
                new RequestAdvanceOvertime(project.Id, planDate, 4, "Deployment window."),
                Token
            )
        );
        var reviewPath = $"{reporting}/reviews/{month:yyyy-MM-dd}";
        var approvalsPath =
            $"{overtime}/approvals/{new DateOnly(planDate.Year, planDate.Month, 1):yyyy-MM-dd}";

        // Positive control: the designated accounts hold the review and approval work.
        Assert.Equal(
            entry.Id,
            Assert
                .Single((await reviewerClient.GetFromJsonAsync<TimeEntry[]>(reviewPath, Token))!)
                .Id
        );
        Assert.Equal(
            plan.Id,
            Assert
                .Single(
                    (
                        await reviewerClient.GetFromJsonAsync<ReportedOvertimeRequest[]>(
                            approvalsPath,
                            Token
                        )
                    )!
                )
                .Id
        );
        employeeClient.Dispose();
        return new(
            admin,
            catalogue,
            project,
            reviewerPerson,
            substitutePerson,
            reviewer.Id,
            reviewerClient,
            entry,
            plan,
            reporting,
            reviewPath,
            overtime,
            approvalsPath
        );
    }

    private sealed record DesignatedRelinkScenario(
        ServiceProvider Admin,
        IProjectCatalogue Catalogue,
        Project Project,
        PersonDetail Reviewer,
        PersonDetail Substitute,
        Guid ReviewerAccountId,
        HttpClient ReviewerClient,
        TimeEntry Entry,
        ReportedOvertimeRequest Plan,
        string ReportingPath,
        string ReviewPath,
        string OvertimePath,
        string ApprovalsPath
    ) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            ReviewerClient.Dispose();
            await Admin.DisposeAsync();
        }
    }
}
