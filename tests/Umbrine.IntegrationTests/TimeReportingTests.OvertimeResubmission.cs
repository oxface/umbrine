using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class TimeReportingTests
{
    // PostgreSQL stores decision times in microseconds; responses carry the in-memory ticks.
    private static readonly TimeSpan Microsecond = TimeSpan.FromMicroseconds(1);

    [Fact]
    public async Task OvertimeResubmission_WorkMovedToAnotherProject_VoidsDecisionsForTheNewApprover()
    {
        var monday = new DateOnly(2026, 9, 14);
        await using var scenario = await CreateResubmissionScenarioAsync(monday);
        var work = await scenario.ReportAsync(scenario.Atlas, monday, 24);
        await scenario.ReportAsync(scenario.Atlas, monday.AddDays(1), 20);
        var approved = await scenario.DecideAsync(
            scenario.AtlasApprover,
            await scenario.RequestAsync(work, 3),
            OvertimeStatus.Approved
        );
        var pending = await scenario.RequestAsync(work, 1);
        Assert.Equal(0, (await scenario.WeekAsync(monday)).UnrequestedHours);

        var moved = await scenario.ResubmitAsync(work, monday, scenario.Boreal, 24);

        var week = await scenario.WeekAsync(monday);
        var voidedApproval = Assert.Single(week.Requests, item => item.Id == approved.Id);
        Assert.Equal(OvertimeStatus.Approved, voidedApproval.Status);
        Assert.Equal(approved.DecidedAt!.Value, voidedApproval.DecidedAt!.Value, Microsecond);
        Assert.Equal("Atlas", voidedApproval.ProjectName);
        Assert.NotNull(voidedApproval.VoidedAt);
        var voidedPending = Assert.Single(week.Requests, item => item.Id == pending.Id);
        Assert.Equal(OvertimeStatus.Pending, voidedPending.Status);
        Assert.NotNull(voidedPending.VoidedAt);
        Assert.Equal(4, week.UnrequestedHours);
        var candidate = Assert.Single(week.Candidates, item => item.EntryId == moved.Id);
        Assert.Equal("Boreal", candidate.ProjectName);
        Assert.Equal(4, candidate.AvailableHours);

        using var staleDecision = await scenario.AtlasApprover.PostAsJsonAsync(
            $"{scenario.Overtime}/requests/{pending.Id}/decision",
            new DecideOvertime(OvertimeStatus.Approved, pending.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.Conflict, staleDecision.StatusCode);
        using var currentDecision = await scenario.AtlasApprover.PostAsJsonAsync(
            $"{scenario.Overtime}/requests/{pending.Id}/decision",
            new DecideOvertime(OvertimeStatus.Approved, voidedPending.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.Conflict, currentDecision.StatusCode);
        var atlasQueue = await scenario.ApprovalsAsync(scenario.AtlasApprover, monday);
        Assert.All(atlasQueue, item => Assert.NotNull(item.VoidedAt));
        Assert.DoesNotContain(
            await ReportingNoticesAsync(scenario.AtlasApprover, scenario.Organization),
            item => item.Key.SubjectId == pending.Id
        );
        Assert.DoesNotContain(
            await ReportingNoticesAsync(scenario.Reporter, scenario.Organization),
            item => item.Key.SubjectId == approved.Id
        );
        Assert.False(await scenario.HasPendingOvertimeAsync(monday));

        var renewed = await scenario.RequestAsync(moved, 4);
        Assert.True(await scenario.HasPendingOvertimeAsync(monday));
        using var formerApprover = await scenario.AtlasApprover.PostAsJsonAsync(
            $"{scenario.Overtime}/requests/{renewed.Id}/decision",
            new DecideOvertime(OvertimeStatus.Approved, renewed.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, formerApprover.StatusCode);
        Assert.Contains(
            await ReportingNoticesAsync(scenario.BorealApprover, scenario.Organization),
            item => item.Key.Kind == "time.overtime-review" && item.Key.SubjectId == renewed.Id
        );
        var decided = await scenario.DecideAsync(
            scenario.BorealApprover,
            renewed,
            OvertimeStatus.Approved
        );
        Assert.Equal("Boreal", decided.ProjectName);
        Assert.Null(decided.VoidedAt);
        Assert.Equal(0, (await scenario.WeekAsync(monday)).UnrequestedHours);
        Assert.False(await scenario.HasPendingOvertimeAsync(monday));
    }

    [Fact]
    public async Task OvertimeResubmission_DateMovedToAnotherWeek_KeepsApprovalInTheNewWeek()
    {
        var monday = new DateOnly(2026, 9, 14);
        var nextMonday = monday.AddDays(7);
        await using var scenario = await CreateResubmissionScenarioAsync(monday);
        var work = await scenario.ReportAsync(scenario.Atlas, monday, 24);
        await scenario.ReportAsync(scenario.Atlas, monday.AddDays(1), 20);
        await scenario.ReportAsync(scenario.Atlas, nextMonday, 20);
        var approved = await scenario.DecideAsync(
            scenario.AtlasApprover,
            await scenario.RequestAsync(work, 3),
            OvertimeStatus.Approved
        );

        await scenario.ResubmitAsync(work, nextMonday.AddDays(1), scenario.Atlas, 24);

        var earlierWeek = await scenario.WeekAsync(monday);
        Assert.Empty(earlierWeek.Requests);
        Assert.Equal(0, earlierWeek.ExcessHours);
        var laterWeek = await scenario.WeekAsync(nextMonday);
        Assert.Equal(4, laterWeek.ExcessHours);
        Assert.Equal(1, laterWeek.UnrequestedHours);
        var kept = Assert.Single(laterWeek.Requests);
        Assert.Equal(approved.Id, kept.Id);
        Assert.Equal(OvertimeStatus.Approved, kept.Status);
        Assert.Equal(approved.DecidedAt!.Value, kept.DecidedAt!.Value, Microsecond);
        Assert.Null(kept.VoidedAt);
        Assert.Equal(nextMonday, kept.WeekStart);
        Assert.Equal(nextMonday.AddDays(1), kept.WorkDate);
        Assert.Equal(3, kept.Hours);
        Assert.Equal(
            approved.Id,
            Assert.Single(await scenario.ApprovalsAsync(scenario.AtlasApprover, monday)).Id
        );
        Assert.False(await scenario.HasPendingOvertimeAsync(monday));
    }

    [Fact]
    public async Task OvertimeResubmission_FewerHoursOnTheSameProject_KeepsApproval()
    {
        var monday = new DateOnly(2026, 9, 14);
        await using var scenario = await CreateResubmissionScenarioAsync(monday);
        var work = await scenario.ReportAsync(scenario.Atlas, monday, 24);
        await scenario.ReportAsync(scenario.Atlas, monday.AddDays(1), 20);
        var approved = await scenario.DecideAsync(
            scenario.AtlasApprover,
            await scenario.RequestAsync(work, 3),
            OvertimeStatus.Approved
        );

        await scenario.ResubmitAsync(work, monday, scenario.Atlas, 22);

        var week = await scenario.WeekAsync(monday);
        Assert.Equal(2, week.ExcessHours);
        Assert.Equal(0, week.UnrequestedHours);
        var kept = Assert.Single(week.Requests);
        Assert.Equal(approved.Id, kept.Id);
        Assert.Equal(OvertimeStatus.Approved, kept.Status);
        Assert.Equal(approved.DecidedAt!.Value, kept.DecidedAt!.Value, Microsecond);
        Assert.Null(kept.VoidedAt);
        Assert.Equal(22, kept.EntryHours);
        Assert.Equal(3, kept.Hours);
        Assert.False(await scenario.HasPendingOvertimeAsync(monday));
    }

    [Fact]
    public async Task OvertimeResubmission_AdvanceCoveredWorkMoved_ReleasesTheAdvanceApproval()
    {
        var monday = new DateOnly(2026, 9, 28);
        var workDate = monday.AddDays(1);
        var clock = new ReportingTestClock(new(2026, 9, 28, 12, 0, 0, TimeSpan.Zero));
        await using var scenario = await CreateResubmissionScenarioAsync(monday, clock);
        var plan = await ReadAsync<ReportedOvertimeRequest>(
            await scenario.Reporter.PutAsJsonAsync(
                $"{scenario.Overtime}/advance-requests/{Guid.NewGuid()}",
                new RequestAdvanceOvertime(scenario.Atlas.Project, workDate, 4),
                Token
            )
        );
        var approvedPlan = await scenario.DecideAsync(
            scenario.AtlasApprover,
            plan,
            OvertimeStatus.Approved
        );

        clock.Now = clock.Now.AddDays(2);
        var work = await scenario.ReportAsync(scenario.Atlas, workDate, 20);
        await scenario.ReportAsync(scenario.Atlas, workDate.AddDays(1), 24);
        var applied = await scenario.RequestAsync(work, 4, approvedPlan.Id);
        Assert.Equal(OvertimeStatus.Approved, applied.Status);

        await scenario.ResubmitAsync(work, workDate, scenario.Boreal, 20);
        var extra = await scenario.ReportAsync(scenario.Atlas, workDate, 2);

        var week = await scenario.WeekAsync(monday);
        var voided = Assert.Single(week.Requests, item => item.Id == applied.Id);
        Assert.Equal(approvedPlan.Id, voided.AdvanceRequestId);
        Assert.NotNull(voided.VoidedAt);
        Assert.Null(Assert.Single(week.Requests, item => item.Id == plan.Id).VoidedAt);
        Assert.Equal(6, week.UnrequestedHours);
        var released = Assert.Single(
            Assert.Single(week.Candidates, item => item.EntryId == extra.Id).AdvanceApprovals
        );
        Assert.Equal(approvedPlan.Id, released.RequestId);
        Assert.Equal(4, released.AvailableHours);
    }

    [Fact]
    public async Task OvertimeResubmission_AdvanceCoveredWorkMovedToAnotherWeek_StillConsumesTheAdvance()
    {
        var monday = new DateOnly(2026, 9, 14);
        var workDate = monday.AddDays(1);
        var clock = new ReportingTestClock(new(2026, 9, 14, 12, 0, 0, TimeSpan.Zero));
        await using var scenario = await CreateResubmissionScenarioAsync(monday, clock);
        var approvedPlan = await scenario.DecideAsync(
            scenario.AtlasApprover,
            await ReadAsync<ReportedOvertimeRequest>(
                await scenario.Reporter.PutAsJsonAsync(
                    $"{scenario.Overtime}/advance-requests/{Guid.NewGuid()}",
                    new RequestAdvanceOvertime(scenario.Atlas.Project, workDate, 4),
                    Token
                )
            ),
            OvertimeStatus.Approved
        );

        clock.Now = clock.Now.AddDays(9);
        var work = await scenario.ReportAsync(scenario.Atlas, workDate, 24);
        await scenario.ReportAsync(scenario.Atlas, workDate.AddDays(1), 20);
        var applied = await scenario.RequestAsync(work, 4, approvedPlan.Id);

        await scenario.ResubmitAsync(work, workDate.AddDays(7), scenario.Atlas, 24);
        var replacement = await scenario.ReportAsync(scenario.Atlas, workDate, 24);

        var week = await scenario.WeekAsync(monday);
        Assert.Equal(4, week.UnrequestedHours);
        Assert.Empty(
            Assert.Single(week.Candidates, item => item.EntryId == replacement.Id).AdvanceApprovals
        );
        var kept = Assert.Single((await scenario.WeekAsync(monday.AddDays(7))).Requests, item =>
            item.Id == applied.Id
        );
        Assert.Equal(OvertimeStatus.Approved, kept.Status);
        Assert.Null(kept.VoidedAt);
        using var doubleUse = await scenario.Reporter.PutAsJsonAsync(
            $"{scenario.Overtime}/requests/{Guid.NewGuid()}",
            new RequestActualOvertime(
                replacement.Id,
                replacement.Version,
                1,
                AdvanceRequestId: approvedPlan.Id
            ),
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, doubleUse.StatusCode);
    }

    private async Task<ResubmissionScenario> CreateResubmissionScenarioAsync(
        DateOnly assignedFrom,
        ReportingTestClock? clock = null
    )
    {
        var reporterSubject = Guid.NewGuid().ToString();
        var reviewerSubject = Guid.NewGuid().ToString();
        var atlasApproverSubject = Guid.NewGuid().ToString();
        var borealApproverSubject = Guid.NewGuid().ToString();
        var reporter = await fixture.Account(reporterSubject);
        var reviewer = await fixture.Account(reviewerSubject);
        var atlasApprover = await fixture.Account(atlasApproverSubject);
        var borealApprover = await fixture.Account(borealApproverSubject);
        await using var global = fixture.Services(reporter.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Overtime resubmission", Token);
        await using var admission = fixture.Services(reporter.Id, organization.Id);
        var reviewerEmail = await AdmitReviewerAsync(admission, reviewer.Id);
        var atlasApproverEmail = await AdmitReviewerAsync(admission, atlasApprover.Id);
        var borealApproverEmail = await AdmitReviewerAsync(admission, borealApprover.Id);

        await using var admin = fixture.Services(reporter.Id, organization.Id, clock: clock);
        var reporterPerson = await LinkPersonAsync(
            admin,
            reporter.Id,
            reporter.Id,
            "Riley Employee"
        );
        var reviewerPerson = await LinkPersonAsync(
            admin,
            reporter.Id,
            reviewer.Id,
            "Morgan Reviewer"
        );
        var atlasApproverPerson = await LinkPersonAsync(
            admin,
            reporter.Id,
            atlasApprover.Id,
            "Taylor Approver"
        );
        var borealApproverPerson = await LinkPersonAsync(
            admin,
            reporter.Id,
            borealApprover.Id,
            "Jordan Approver"
        );
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(
            reporter.Id,
            new(ProjectPermissions.ManageCatalogue, true, 0),
            Token
        );
        await grants.ChangeAsync(
            reporter.Id,
            new(ProjectPermissions.ManageAssignments, true, 0),
            Token
        );

        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var assignments = admin.GetRequiredService<IProjectAssignments>();
        var atlas = await ConfigureAsync("Atlas", atlasApproverPerson.Id);
        var boreal = await ConfigureAsync("Boreal", borealApproverPerson.Id);

        var application = clock is null
            ? null
            : fixture.Application.WithWebHostBuilder(builder =>
                builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(clock))
            );
        var scenario = new ResubmissionScenario(
            application,
            CreateClient(reporterSubject),
            CreateClient(reviewerSubject, reviewerEmail),
            CreateClient(atlasApproverSubject, atlasApproverEmail),
            CreateClient(borealApproverSubject, borealApproverEmail),
            organization.Slug,
            atlas,
            boreal
        );
        foreach (var client in scenario.Clients)
            await SetCsrfAsync(client);

        await ReadAsync<BusinessPermissionGrant>(
            await scenario.Reporter.PutAsJsonAsync(
                $"/api/organizations/{organization.Slug}/business-grants/{reporter.Id}",
                new ChangeBusinessGrant(TimeReportingPermissions.ViewCoverage, true, 0),
                Token
            )
        );
        return scenario;

        async Task<(Guid Project, Guid Article)> ConfigureAsync(string name, Guid approverId)
        {
            var project = await catalogue.CreateProjectAsync(new(name, null), Token);
            var article = await catalogue.AddArticleAsync(project.Id, new("Support"), Token);
            await catalogue.ConfigureTimeReportReviewerAsync(
                project.Id,
                new(reviewerPerson.Id, null),
                Token
            );
            await catalogue.ConfigureOvertimeApproverAsync(
                project.Id,
                new(approverId, null),
                Token
            );
            await assignments.CreateAssignmentAsync(
                project.Id,
                new(reporterPerson.Id, "Developer", assignedFrom, null),
                Token
            );
            return (project.Id, article.Id);
        }

        HttpClient CreateClient(string subject, string? email = null)
        {
            if (application is null)
                return fixture.Client(subject, email);

            var client = application.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    BaseAddress = new Uri("https://localhost"),
                    AllowAutoRedirect = false,
                }
            );
            client.DefaultRequestHeaders.Add("Test-Subject", subject);
            if (email is not null)
            {
                client.DefaultRequestHeaders.Add("Test-Email", email);
                client.DefaultRequestHeaders.Add("Test-Email-Verified", "true");
            }

            return client;
        }
    }

    /// <summary>One reporter with Atlas and Boreal work, a shared time-report reviewer and a
    /// separate overtime approver for each project.</summary>
    private sealed class ResubmissionScenario(
        IAsyncDisposable? application,
        HttpClient reporter,
        HttpClient reviewer,
        HttpClient atlasApprover,
        HttpClient borealApprover,
        string organization,
        (Guid Project, Guid Article) atlas,
        (Guid Project, Guid Article) boreal
    ) : IAsyncDisposable
    {
        public HttpClient Reporter { get; } = reporter;
        public HttpClient AtlasApprover { get; } = atlasApprover;
        public HttpClient BorealApprover { get; } = borealApprover;
        public string Organization { get; } = organization;
        public (Guid Project, Guid Article) Atlas { get; } = atlas;
        public (Guid Project, Guid Article) Boreal { get; } = boreal;
        public HttpClient[] Clients => [Reporter, reviewer, AtlasApprover, BorealApprover];
        private string Time => $"/api/organizations/{Organization}/time-reporting";
        public string Overtime => $"{Time}/overtime";

        public async Task<TimeEntry> ReportAsync(
            (Guid Project, Guid Article) project,
            DateOnly workDate,
            decimal hours
        )
        {
            var draft = await ReadAsync<TimeEntry>(
                await Reporter.PostAsJsonAsync(
                    $"{MonthPath(workDate)}/entries",
                    new CreateTimeEntry(workDate, project.Project, project.Article, hours, false),
                    Token
                )
            );
            return await SubmitAsync(draft);
        }

        /// <summary>Returns the work through its reviewer, then revises and resubmits it.</summary>
        public async Task<TimeEntry> ResubmitAsync(
            TimeEntry work,
            DateOnly workDate,
            (Guid Project, Guid Article) project,
            decimal hours
        )
        {
            var returned = await ReadAsync<TimeEntry>(
                await reviewer.PostAsJsonAsync(
                    $"{Time}/reviews/{work.Id}/return",
                    new ReturnTimeEntry("Correct the attribution.", work.Version),
                    Token
                )
            );
            var revised = await ReadAsync<TimeEntry>(
                await Reporter.PutAsJsonAsync(
                    $"{MonthPath(work.WorkDate)}/entries/{work.Id}",
                    new ReviseTimeEntry(
                        workDate,
                        project.Project,
                        project.Article,
                        hours,
                        false,
                        returned.Version
                    ),
                    Token
                )
            );
            return await SubmitAsync(revised);
        }

        public Task<ReportedOvertimeRequest> RequestAsync(
            TimeEntry work,
            decimal hours,
            Guid? advanceRequestId = null
        ) =>
            ReadOvertimeAsync(
                Reporter.PutAsJsonAsync(
                    $"{Overtime}/requests/{Guid.NewGuid()}",
                    new RequestActualOvertime(
                        work.Id,
                        work.Version,
                        hours,
                        AdvanceRequestId: advanceRequestId
                    ),
                    Token
                )
            );

        public Task<ReportedOvertimeRequest> DecideAsync(
            HttpClient approver,
            ReportedOvertimeRequest request,
            OvertimeStatus decision
        ) =>
            ReadOvertimeAsync(
                approver.PostAsJsonAsync(
                    $"{Overtime}/requests/{request.Id}/decision",
                    new DecideOvertime(decision, request.Version),
                    Token
                )
            );

        public async Task<OvertimeWeek> WeekAsync(DateOnly date) =>
            await ReadAsync<OvertimeWeek>(
                await Reporter.GetAsync($"{Overtime}/weeks/{date:yyyy-MM-dd}", Token)
            );

        public async Task<ReportedOvertimeRequest[]> ApprovalsAsync(
            HttpClient approver,
            DateOnly date
        ) =>
            await ReadAsync<ReportedOvertimeRequest[]>(
                await approver.GetAsync($"{Overtime}/approvals/{date:yyyy-MM-01}", Token)
            );

        public async Task<bool> HasPendingOvertimeAsync(DateOnly date)
        {
            var coverage = await ReadAsync<OrganizationReportingCoverage>(
                await Reporter.GetAsync(
                    $"{Time}/coverage/people?period=Month&date={date:yyyy-MM-dd}",
                    Token
                )
            );
            var person = Assert.Single(coverage.People.Items, item =>
                item.PersonName == "Riley Employee"
            );
            return Assert.IsType<ReportingMonthReadiness>(person.Readiness).HasPendingOvertime;
        }

        public async ValueTask DisposeAsync()
        {
            foreach (var client in Clients)
                client.Dispose();

            if (application is not null)
                await application.DisposeAsync();
        }

        private string MonthPath(DateOnly date) => $"{Time}/months/{date:yyyy-MM-01}";

        private async Task<TimeEntry> SubmitAsync(TimeEntry entry) =>
            Assert.Single(
                await ReadAsync<TimeEntry[]>(
                    await Reporter.PostAsJsonAsync(
                        $"{MonthPath(entry.WorkDate)}/submit",
                        new TimeEntryBatch([new(entry.Id, entry.Version)]),
                        Token
                    )
                )
            );

        private static async Task<ReportedOvertimeRequest> ReadOvertimeAsync(
            Task<HttpResponseMessage> response
        )
        {
            using var message = await response;
            return await ReadAsync<ReportedOvertimeRequest>(message);
        }
    }
}
