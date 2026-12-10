using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.Server.Notifications;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class TimeReportingTests
{
    private static async Task<JsonElement> ReadDesignationNoticeAsync(
        HttpClient client,
        string organization,
        string kind
    )
    {
        var feed = await client.GetFromJsonAsync<JsonElement>(
            $"/api/organizations/{organization}/employee/notifications",
            Token
        );
        return Assert.Single(
            feed.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("workflow")),
            item =>
                item.ValueKind == JsonValueKind.Object
                && item.GetProperty("notice").GetProperty("key").GetProperty("kind").GetString()
                    == kind
        );
    }

    private static async Task MarkDesignationNoticeReadAsync(
        HttpClient client,
        string organization,
        string kind
    )
    {
        var notice = await ReadDesignationNoticeAsync(client, organization, kind);
        using var response = await client.PutAsJsonAsync(
            $"/api/organizations/{organization}/employee/notifications/workflow/read",
            notice.GetProperty("notice").GetProperty("key"),
            Token
        );
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private static async Task<int> DeliverDesignationNoticeAsync(
        HttpClient client,
        IServiceProvider admin,
        INotificationAudience audience,
        NotificationOrganization organization,
        Guid recipient,
        string kind
    )
    {
        var receipts = admin.GetRequiredService<IWorkflowNoticeReceipts>();
        var source = new DesignationNoticeSource(client, organization.Slug, kind);
        using var logger = LoggerFactory.Create(builder => builder.AddConsole());
        var delivery = new WorkflowNotices(
            [source],
            receipts,
            logger.CreateLogger<WorkflowNotices>()
        );
        var sent = 0;
        await delivery.DeliverAsync(
            (_, _, _, _, _) =>
            {
                sent++;
                return Task.FromResult(true);
            },
            new() { ProjectsOrigin = "https://projects.example.test" },
            organization,
            recipient,
            audience,
            Token
        );
        return sent;
    }

    private sealed class DesignationNoticeSource(
        HttpClient client,
        string organization,
        string kind
    ) : IWorkflowNoticeSource
    {
        public async Task<IReadOnlyList<WorkflowNotice>> ListCurrentAsync(
            CancellationToken cancellationToken
        ) =>
            (await ReportingNoticesAsync(client, organization))
                .Where(notice => notice.Key.Kind == kind)
                .ToArray();
    }

    [Fact]
    public async Task Unit_OvertimeReassignmentNotice_UsesTheDesignationThatMadePendingWorkActionable()
    {
        const string kind = "time.overtime-approver-reassignment";
        var ownerSubject = Guid.NewGuid().ToString();
        var colleagueSubject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(ownerSubject);
        var colleague = await fixture.Account(colleagueSubject);
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Overtime notice occurrence", Token);
        var audience = global.GetRequiredService<INotificationAudience>();
        var ownerEmail = $"{owner.Id:N}@example.test";
        await audience.RecordVerifiedEmailAsync(owner.Id, ownerEmail, Token);
        var target = await audience.FindEmailTargetAsync(organization.Id, owner.Id, Token);
        Assert.NotNull(target);
        var cutoff = target.EmailSince.AddTicks(
            -(target.EmailSince.UtcTicks % TimeSpan.TicksPerSecond)
        );
        var clock = new ReportingTestClock(cutoff.AddHours(-2));
        await using var admin = fixture.Services(owner.Id, organization.Id, clock: clock);
        var colleagueEmail = await AdmitReviewerAsync(admin, colleague.Id);
        var requester = await LinkPersonAsync(admin, owner.Id, owner.Id, "Requester");
        var alternate = await LinkPersonAsync(admin, owner.Id, colleague.Id, "Alternate approver");
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner.Id, new(ProjectPermissions.ManageCatalogue, true, 0), Token);
        await grants.ChangeAsync(
            owner.Id,
            new(ProjectPermissions.ManageAssignments, true, 0),
            Token
        );

        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var project = await catalogue.CreateProjectAsync(new("Atlas", null), Token);
        await catalogue.AddArticleAsync(project.Id, new("Support"), Token);
        var workDate = DateOnly.FromDateTime(cutoff.UtcDateTime.AddDays(1));
        await admin
            .GetRequiredService<IProjectAssignments>()
            .CreateAssignmentAsync(
                project.Id,
                new(requester.Id, "Developer", workDate, null),
                Token
            );
        await catalogue.ConfigureOvertimeApproverAsync(project.Id, new(requester.Id, null), Token);

        await using var application = fixture.Application.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(clock))
        );
        using var requesterClient = await ClientAsync(application, ownerSubject, ownerEmail);
        using var colleagueClient = await ClientAsync(
            application,
            colleagueSubject,
            colleagueEmail
        );
        clock.Now = cutoff.AddHours(-1);
        var plan = await ReadAsync<ReportedOvertimeRequest>(
            await requesterClient.PutAsJsonAsync(
                $"/api/organizations/{organization.Slug}/time-reporting/overtime/advance-requests/{Guid.NewGuid()}",
                new RequestAdvanceOvertime(project.Id, workDate, 4, "Deployment window."),
                Token
            )
        );
        var oldNotice = await SingleNoticeAsync();
        Assert.Equal(plan.RequestedAt, oldNotice.ActivityAt);
        Assert.False(target.Covers(oldNotice.ActivityAt));

        await catalogue.ConfigureOvertimeApproverAsync(
            project.Id,
            new(alternate.Id, requester.Id),
            Token
        );
        Assert.DoesNotContain(
            await ReportingNoticesAsync(requesterClient, organization.Slug),
            notice => notice.Key.Kind == kind
        );
        Assert.Contains(await ReportingNoticesAsync(colleagueClient, organization.Slug), notice =>
            notice.Key.Kind == "time.advance-overtime-review" && notice.Key.SubjectId == plan.Id
        );

        var designatedAt = cutoff.AddMinutes(1);
        clock.Now = designatedAt;
        await catalogue.ConfigureOvertimeApproverAsync(
            project.Id,
            new(requester.Id, alternate.Id),
            Token
        );
        clock.Now = cutoff.AddMinutes(5);
        var reopened = await SingleNoticeAsync();
        Assert.Equal(designatedAt, reopened.ActivityAt);
        Assert.True(target.Covers(reopened.ActivityAt));
        Assert.NotEqual(oldNotice.Key, reopened.Key);

        var notifications = $"/api/organizations/{organization.Slug}/employee/notifications";
        var workflow = await CurrentWorkflowAsync();
        Assert.False(workflow.GetProperty("isRead").GetBoolean());
        var wireKey = workflow.GetProperty("notice").GetProperty("key");
        Assert.Equal(
            reopened.Key.Occurrence.ToString(CultureInfo.InvariantCulture),
            wireKey.GetProperty("occurrence").GetString()
        );
        using var unavailable = await colleagueClient.PutAsJsonAsync(
            $"{notifications}/workflow/read",
            wireKey,
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, unavailable.StatusCode);
        Assert.False((await CurrentWorkflowAsync()).GetProperty("isRead").GetBoolean());

        using var marked = await requesterClient.PutAsJsonAsync(
            $"{notifications}/workflow/read",
            wireKey,
            Token
        );
        Assert.Equal(HttpStatusCode.NoContent, marked.StatusCode);
        var readBack = await CurrentWorkflowAsync();
        Assert.Equal(
            wireKey.GetRawText(),
            readBack.GetProperty("notice").GetProperty("key").GetRawText()
        );
        Assert.True(readBack.GetProperty("isRead").GetBoolean());
        Assert.DoesNotContain(
            await ReportingNoticesAsync(colleagueClient, organization.Slug),
            notice => notice.Key.Kind == kind
        );

        await catalogue.ConfigureOvertimeApproverAsync(
            project.Id,
            new(requester.Id, requester.Id),
            Token
        );
        clock.Now = cutoff.AddMinutes(15);
        Assert.Equal(reopened, await SingleNoticeAsync());

        await catalogue.ConfigureOvertimeApproverAsync(
            project.Id,
            new(alternate.Id, requester.Id),
            Token
        );
        clock.Now = designatedAt;
        await catalogue.ConfigureOvertimeApproverAsync(
            project.Id,
            new(requester.Id, alternate.Id),
            Token
        );
        var reopenedAgain = await SingleNoticeAsync();
        Assert.Equal(designatedAt, reopenedAgain.ActivityAt);
        Assert.NotEqual(reopened.Key, reopenedAgain.Key);
        Assert.False((await CurrentWorkflowAsync()).GetProperty("isRead").GetBoolean());

        async Task<JsonElement> CurrentWorkflowAsync()
        {
            var feed = await requesterClient.GetFromJsonAsync<JsonElement>(notifications, Token);
            return Assert.Single(
                feed.GetProperty("items")
                    .EnumerateArray()
                    .Select(item => item.GetProperty("workflow")),
                item =>
                    item.ValueKind == JsonValueKind.Object
                    && item.GetProperty("notice").GetProperty("key").GetProperty("kind").GetString()
                        == kind
            );
        }

        async Task<WorkflowNotice> SingleNoticeAsync() =>
            Assert.Single(await ReportingNoticesAsync(requesterClient, organization.Slug), notice =>
                notice.Key.Kind == kind && notice.Key.SubjectId == project.Id
            );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Unit_BlockedOvertimeAfterSameAccountRelink_KeepsReadAndEmailReceipts(
        bool unlinkBeforeSuspension
    )
    {
        const string kind = "time.overtime-approver-reassignment";
        var ownerSubject = Guid.NewGuid().ToString();
        var departingSubject = Guid.NewGuid().ToString();
        var alternateSubject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(ownerSubject);
        var departing = await fixture.Account(departingSubject);
        var alternate = await fixture.Account(alternateSubject);
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync(
                unlinkBeforeSuspension
                    ? "Approver unlinked then suspended"
                    : "Approver suspended then unlinked",
                Token
            );
        var audience = global.GetRequiredService<INotificationAudience>();
        var ownerEmail = $"{owner.Id:N}@example.test";
        await audience.RecordVerifiedEmailAsync(owner.Id, ownerEmail, Token);
        var target = Assert.IsType<NotificationEmailTarget>(
            await audience.FindEmailTargetAsync(organization.Id, owner.Id, Token)
        );
        var cutoff = target.EmailSince.AddTicks(
            -(target.EmailSince.UtcTicks % TimeSpan.TicksPerSecond)
        );
        var clock = new ReportingTestClock(cutoff.AddHours(-3));
        var notificationOrganization = new NotificationOrganization(
            organization.Id,
            organization.Slug,
            organization.Name
        );
        await using var admission = fixture.Services(owner.Id, organization.Id);
        await AdmitReviewerAsync(admission, departing.Id);
        var alternateEmail = await AdmitReviewerAsync(admission, alternate.Id);
        await using var admin = fixture.Services(owner.Id, organization.Id, clock: clock);
        var requester = await LinkPersonAsync(admin, owner.Id, owner.Id, "Riley Requester");
        var departingPerson = await LinkPersonAsync(
            admin,
            owner.Id,
            departing.Id,
            "Dana Departing"
        );
        var alternatePerson = await LinkPersonAsync(
            admin,
            owner.Id,
            alternate.Id,
            "Alex Alternate"
        );
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner.Id, new(ProjectPermissions.ManageCatalogue, true, 0), Token);
        await grants.ChangeAsync(
            owner.Id,
            new(ProjectPermissions.ManageAssignments, true, 0),
            Token
        );

        var workDate = DateOnly.FromDateTime(cutoff.UtcDateTime.AddDays(1));
        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var project = await catalogue.CreateProjectAsync(new("Atlas", null), Token);
        await catalogue.AddArticleAsync(project.Id, new("Support"), Token);
        await admin
            .GetRequiredService<IProjectAssignments>()
            .CreateAssignmentAsync(
                project.Id,
                new(requester.Id, "Developer", workDate, null),
                Token
            );
        await catalogue.ConfigureOvertimeApproverAsync(
            project.Id,
            new(departingPerson.Id, null),
            Token
        );

        await using var application = fixture.Application.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(clock))
        );
        using var requesterClient = await ClientAsync(application, ownerSubject, ownerEmail);
        using var alternateClient = await ClientAsync(
            application,
            alternateSubject,
            alternateEmail
        );
        var overtime = $"/api/organizations/{organization.Slug}/time-reporting/overtime";
        var plan = await ReadAsync<ReportedOvertimeRequest>(
            await requesterClient.PutAsJsonAsync(
                $"{overtime}/advance-requests/{Guid.NewGuid()}",
                new RequestAdvanceOvertime(project.Id, workDate, 4, "Deployment window."),
                Token
            )
        );
        Assert.False((await ReadPlanAsync()).AwaitsApproverReassignment);
        Assert.DoesNotContain(
            await ReportingNoticesAsync(requesterClient, organization.Slug),
            notice => notice.Key.Kind == kind
        );

        Assert.False(target.Covers(plan.RequestedAt));
        var organizationAccess = admin.GetRequiredService<IOrganizationAccess>();
        var membership = (await organizationAccess.ListMembersAsync(Token)).Single(member =>
            member.UserId == departing.Id
        );
        clock.Now = cutoff.AddHours(1);
        await organizationAccess.SuspendMembershipAsync(departing.Id, membership.Version, Token);

        Assert.True((await ReadPlanAsync()).AwaitsApproverReassignment);
        var reassignment = Assert.Single(
            await ReportingNoticesAsync(requesterClient, organization.Slug),
            item => item.Key.Kind == kind
        );
        Assert.Equal(project.Id, reassignment.Key.SubjectId);
        Assert.Equal(WorkflowNoticePortal.Projects, reassignment.Portal);
        Assert.Equal($"/projects/{project.Id:D}", reassignment.Path);
        Assert.Equal(clock.Now, reassignment.ActivityAt);
        Assert.True(target.Covers(reassignment.ActivityAt));
        Assert.Equal(1, await DeliverAsync());
        Assert.Equal(0, await DeliverAsync());
        await MarkDesignationNoticeReadAsync(requesterClient, organization.Slug, kind);
        Assert.True(
            (await ReadDesignationNoticeAsync(requesterClient, organization.Slug, kind))
                .GetProperty("isRead")
                .GetBoolean()
        );
        Assert.DoesNotContain(
            await ReportingNoticesAsync(alternateClient, organization.Slug),
            item => item.Key.Kind == kind
        );

        await catalogue.ConfigureOvertimeApproverAsync(
            project.Id,
            new(alternatePerson.Id, departingPerson.Id),
            Token
        );

        Assert.False((await ReadPlanAsync()).AwaitsApproverReassignment);
        Assert.DoesNotContain(
            await ReportingNoticesAsync(requesterClient, organization.Slug),
            item => item.Key.Kind == kind
        );
        Assert.Contains(await ReportingNoticesAsync(alternateClient, organization.Slug), item =>
            item.Key.Kind == "time.advance-overtime-review" && item.Key.SubjectId == plan.Id
        );

        var people = admin.GetRequiredService<IPeople>();
        clock.Now = cutoff.AddHours(2);
        var unlinked = await people.UnlinkAccountAsync(
            alternatePerson.Slug,
            new("Review the account link", alternatePerson.Version),
            Token
        );
        Assert.True((await ReadPlanAsync()).AwaitsApproverReassignment);
        var unlinkNotice = Assert.Single(
            await ReportingNoticesAsync(requesterClient, organization.Slug),
            item => item.Key.Kind == kind
        );
        Assert.Equal(clock.Now, unlinkNotice.ActivityAt);
        if (!unlinkBeforeSuspension)
        {
            clock.Now = cutoff.AddHours(2).AddMinutes(30);
            alternatePerson = await people.LinkAccountAsync(
                alternatePerson.Slug,
                new(alternate.Id, unlinked.Version),
                Token
            );
            Assert.False((await ReadPlanAsync()).AwaitsApproverReassignment);
        }

        // Suspension after an ordinary relink is a new block. If still unlinked, it is not.
        var replacement = (await organizationAccess.ListMembersAsync(Token)).Single(member =>
            member.UserId == alternate.Id
        );
        clock.Now = cutoff.AddHours(3);
        await organizationAccess.SuspendMembershipAsync(alternate.Id, replacement.Version, Token);

        Assert.True((await ReadPlanAsync()).AwaitsApproverReassignment);
        var recurred = Assert.Single(
            await ReportingNoticesAsync(requesterClient, organization.Slug),
            item => item.Key.Kind == kind
        );
        Assert.NotEqual(reassignment.Key, recurred.Key);
        if (unlinkBeforeSuspension)
            Assert.Equal(unlinkNotice, recurred);
        else
        {
            Assert.NotEqual(unlinkNotice.Key, recurred.Key);
            Assert.Equal(clock.Now, recurred.ActivityAt);
        }

        Assert.True(target.Covers(recurred.ActivityAt));
        Assert.False(
            (await ReadDesignationNoticeAsync(requesterClient, organization.Slug, kind))
                .GetProperty("isRead")
                .GetBoolean()
        );
        Assert.Equal(1, await DeliverAsync());
        Assert.Equal(0, await DeliverAsync());
        await MarkDesignationNoticeReadAsync(requesterClient, organization.Slug, kind);

        replacement = (await organizationAccess.ListMembersAsync(Token)).Single(member =>
            member.UserId == alternate.Id
        );
        clock.Now = cutoff.AddHours(4);
        await organizationAccess.ReadmitMembershipAsync(
            alternate.Id,
            new(replacement.Version, "Returned"),
            Token
        );
        Assert.True((await ReadPlanAsync()).AwaitsApproverReassignment);
        Assert.Equal(
            recurred,
            Assert.Single(await ReportingNoticesAsync(requesterClient, organization.Slug), item =>
                item.Key.Kind == kind
            )
        );
        Assert.Equal(0, await DeliverAsync());

        clock.Now = cutoff.AddHours(5);
        if (!unlinkBeforeSuspension)
            unlinked = await people.UnlinkAccountAsync(
                alternatePerson.Slug,
                new("Refresh the same account link", alternatePerson.Version),
                Token
            );

        clock.Now = cutoff.AddHours(6);
        await people.LinkAccountAsync(
            alternatePerson.Slug,
            new(alternate.Id, unlinked.Version),
            Token
        );
        Assert.True((await ReadPlanAsync()).AwaitsApproverReassignment);
        using var refused = await alternateClient.PostAsJsonAsync(
            $"{overtime}/requests/{plan.Id:D}/decision",
            new DecideOvertime(OvertimeStatus.Approved, plan.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
        var afterRelink = Assert.Single(
            await ReportingNoticesAsync(requesterClient, organization.Slug),
            item => item.Key.Kind == kind
        );
        Assert.True(target.Covers(afterRelink.ActivityAt));
        Assert.Equal(recurred, afterRelink);
        Assert.True(
            (await ReadDesignationNoticeAsync(requesterClient, organization.Slug, kind))
                .GetProperty("isRead")
                .GetBoolean()
        );
        Assert.Equal(0, await DeliverAsync());

        Task<int> DeliverAsync() =>
            DeliverDesignationNoticeAsync(
                requesterClient,
                admin,
                audience,
                notificationOrganization,
                owner.Id,
                kind
            );

        async Task<ReportedOvertimeRequest> ReadPlanAsync() =>
            Assert.Single(
                (
                    await ReadAsync<OvertimeWeek>(
                        await requesterClient.GetAsync(
                            $"{overtime}/weeks/{workDate:yyyy-MM-dd}",
                            Token
                        )
                    )
                ).Requests,
                item => item.Id == plan.Id
            );
    }

    [Fact]
    public async Task Unit_BlockedOvertimeAcrossOtherAccountLinks_KeepsLossUntilConfirmedAccountReturns()
    {
        const string kind = "time.overtime-approver-reassignment";
        var ownerSubject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(ownerSubject);
        var approver = await fixture.Account(Guid.NewGuid().ToString());
        var alternate = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Approver linked to another account", Token);
        var audience = global.GetRequiredService<INotificationAudience>();
        var ownerEmail = $"{owner.Id:N}@example.test";
        await audience.RecordVerifiedEmailAsync(owner.Id, ownerEmail, Token);
        var target = Assert.IsType<NotificationEmailTarget>(
            await audience.FindEmailTargetAsync(organization.Id, owner.Id, Token)
        );
        var cutoff = target.EmailSince.AddTicks(
            -(target.EmailSince.UtcTicks % TimeSpan.TicksPerSecond)
        );
        var clock = new ReportingTestClock(cutoff.AddHours(-4));
        var notificationOrganization = new NotificationOrganization(
            organization.Id,
            organization.Slug,
            organization.Name
        );
        await using var admission = fixture.Services(owner.Id, organization.Id);
        await AdmitReviewerAsync(admission, approver.Id);
        await AdmitReviewerAsync(admission, alternate.Id);
        await using var admin = fixture.Services(owner.Id, organization.Id, clock: clock);

        // The alternate account carries its own admission, distinct from the confirmed approver's.
        var organizationAccess = admin.GetRequiredService<IOrganizationAccess>();
        var member = (await organizationAccess.ListMembersAsync(Token)).Single(item =>
            item.UserId == alternate.Id
        );
        await organizationAccess.SuspendMembershipAsync(alternate.Id, member.Version, Token);
        member = (await organizationAccess.ListMembersAsync(Token)).Single(item =>
            item.UserId == alternate.Id
        );
        await organizationAccess.ReadmitMembershipAsync(
            alternate.Id,
            new(member.Version, "Returned"),
            Token
        );

        clock.Now = cutoff.AddHours(-3);
        var requester = await LinkPersonAsync(admin, owner.Id, owner.Id, "Riley Requester");
        var approverPerson = await LinkPersonAsync(admin, owner.Id, approver.Id, "Dana Approver");
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner.Id, new(ProjectPermissions.ManageCatalogue, true, 0), Token);
        await grants.ChangeAsync(
            owner.Id,
            new(ProjectPermissions.ManageAssignments, true, 0),
            Token
        );
        var workDate = DateOnly.FromDateTime(cutoff.UtcDateTime.AddDays(1));
        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var project = await catalogue.CreateProjectAsync(new("Atlas", null), Token);
        await catalogue.AddArticleAsync(project.Id, new("Support"), Token);
        await admin
            .GetRequiredService<IProjectAssignments>()
            .CreateAssignmentAsync(
                project.Id,
                new(requester.Id, "Developer", workDate, null),
                Token
            );
        await catalogue.ConfigureOvertimeApproverAsync(
            project.Id,
            new(approverPerson.Id, null),
            Token
        );

        await using var application = fixture.Application.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(clock))
        );
        using var requesterClient = await ClientAsync(application, ownerSubject, ownerEmail);
        var overtime = $"/api/organizations/{organization.Slug}/time-reporting/overtime";
        var plan = await ReadAsync<ReportedOvertimeRequest>(
            await requesterClient.PutAsJsonAsync(
                $"{overtime}/advance-requests/{Guid.NewGuid()}",
                new RequestAdvanceOvertime(project.Id, workDate, 4, "Deployment window."),
                Token
            )
        );
        Assert.False((await ReadPlanAsync()).AwaitsApproverReassignment);

        var people = admin.GetRequiredService<IPeople>();
        clock.Now = cutoff.AddHours(-2);
        var unlinked = await people.UnlinkAccountAsync(
            approverPerson.Slug,
            new("Replace the account", approverPerson.Version),
            Token
        );
        var original = await NoticeAsync();
        Assert.Equal(clock.Now, original.ActivityAt);
        Assert.False(target.Covers(original.ActivityAt));
        Assert.Equal(0, await DeliverAsync());

        clock.Now = cutoff.AddHours(-1);
        var relinked = await people.LinkAccountAsync(
            approverPerson.Slug,
            new(alternate.Id, unlinked.Version),
            Token
        );
        Assert.True((await ReadPlanAsync()).AwaitsApproverReassignment);
        Assert.Equal(original, await NoticeAsync());

        // Removing the other account keeps the unchanged block, its date and its in-app-only receipt.
        clock.Now = cutoff.AddHours(1);
        unlinked = await people.UnlinkAccountAsync(
            approverPerson.Slug,
            new("Remove the replacement account", relinked.Version),
            Token
        );
        Assert.True((await ReadPlanAsync()).AwaitsApproverReassignment);
        Assert.Equal(original, await NoticeAsync());
        Assert.Equal(0, await DeliverAsync());

        // Relinking the confirmed account restores the approver; a later loss is a new episode.
        clock.Now = cutoff.AddHours(2);
        var restored = await people.LinkAccountAsync(
            approverPerson.Slug,
            new(approver.Id, unlinked.Version),
            Token
        );
        Assert.False((await ReadPlanAsync()).AwaitsApproverReassignment);
        Assert.DoesNotContain(
            await ReportingNoticesAsync(requesterClient, organization.Slug),
            item => item.Key.Kind == kind
        );

        clock.Now = cutoff.AddHours(3);
        await people.UnlinkAccountAsync(
            approverPerson.Slug,
            new("Leaving the approver role", restored.Version),
            Token
        );
        var renewed = await NoticeAsync();
        Assert.NotEqual(original.Key, renewed.Key);
        Assert.Equal(clock.Now, renewed.ActivityAt);
        Assert.True(target.Covers(renewed.ActivityAt));
        Assert.Equal(1, await DeliverAsync());
        Assert.Equal(0, await DeliverAsync());

        async Task<WorkflowNotice> NoticeAsync() =>
            Assert.Single(await ReportingNoticesAsync(requesterClient, organization.Slug), item =>
                item.Key.Kind == kind
            );

        Task<int> DeliverAsync() =>
            DeliverDesignationNoticeAsync(
                requesterClient,
                admin,
                audience,
                notificationOrganization,
                owner.Id,
                kind
            );

        async Task<ReportedOvertimeRequest> ReadPlanAsync() =>
            Assert.Single(
                (
                    await ReadAsync<OvertimeWeek>(
                        await requesterClient.GetAsync(
                            $"{overtime}/weeks/{workDate:yyyy-MM-dd}",
                            Token
                        )
                    )
                ).Requests,
                item => item.Id == plan.Id
            );
    }

    [Fact]
    public async Task AdvanceOvertime_ApprovedPlan_CoversOnlyMatchingReportedExcessUpToItsHours()
    {
        var employeeSubject = Guid.NewGuid().ToString();
        var approverSubject = Guid.NewGuid().ToString();
        var employeeAccount = await fixture.Account(employeeSubject);
        var approverAccount = await fixture.Account(approverSubject);
        await using var global = fixture.Services(employeeAccount.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Advance overtime", Token);
        await using var admission = fixture.Services(employeeAccount.Id, organization.Id);
        var approverEmail = await AdmitReviewerAsync(admission, approverAccount.Id);
        var clock = new ReportingTestClock(new(2026, 9, 28, 12, 0, 0, TimeSpan.Zero));
        await using var admin = fixture.Services(employeeAccount.Id, organization.Id, clock: clock);
        var employeePerson = await LinkPersonAsync(
            admin,
            employeeAccount.Id,
            employeeAccount.Id,
            "Riley Employee"
        );
        var approverPerson = await LinkPersonAsync(
            admin,
            employeeAccount.Id,
            approverAccount.Id,
            "Taylor Approver"
        );
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(
            employeeAccount.Id,
            new(ProjectPermissions.ManageCatalogue, true, 0),
            Token
        );
        await grants.ChangeAsync(
            employeeAccount.Id,
            new(ProjectPermissions.ManageAssignments, true, 0),
            Token
        );

        var workDate = new DateOnly(2026, 9, 29);
        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var project = await catalogue.CreateProjectAsync(new("Atlas", null), Token);
        var article = await catalogue.AddArticleAsync(project.Id, new("Support"), Token);
        var assignments = admin.GetRequiredService<IProjectAssignments>();
        await assignments.CreateAssignmentAsync(
            project.Id,
            new(employeePerson.Id, "Developer", workDate, null),
            Token
        );
        await catalogue.ConfigureTimeReportReviewerAsync(
            project.Id,
            new(employeePerson.Id, null, approverPerson.Id),
            Token
        );
        await catalogue.ConfigureOvertimeApproverAsync(
            project.Id,
            new(employeePerson.Id, null),
            Token
        );

        await using var application = fixture.Application.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(clock))
        );
        using var employee = CreateClient(employeeSubject);
        using var approver = CreateClient(approverSubject, approverEmail);
        await SetCsrfAsync(employee);
        await SetCsrfAsync(approver);

        var organizationPath = $"/api/organizations/{organization.Slug}";
        await ReadAsync<BusinessPermissionGrant>(
            await employee.PutAsJsonAsync(
                $"{organizationPath}/business-grants/{employeeAccount.Id}",
                new ChangeBusinessGrant(TimeReportingPermissions.ViewCoverage, true, 0),
                Token
            )
        );
        var time = $"{organizationPath}/time-reporting";
        var overtime = $"{time}/overtime";
        var weekPath = $"{overtime}/weeks/{workDate:yyyy-MM-dd}";
        var monthPath = $"{time}/months/2026-09-01";
        var approvalsPath = $"{overtime}/approvals/2026-09-01";
        var planBody = new RequestAdvanceOvertime(project.Id, workDate, 4, "Deployment window.");
        var planPath = $"{overtime}/advance-requests/{Guid.NewGuid()}";

        using var past = await employee.PutAsJsonAsync(
            planPath,
            planBody with
            {
                WorkDate = workDate.AddDays(-2),
            },
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, past.StatusCode);
        using var unassigned = await employee.PutAsJsonAsync(
            planPath,
            planBody with
            {
                WorkDate = workDate.AddDays(-1),
            },
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, unassigned.StatusCode);

        var plan = await ReadAsync<ReportedOvertimeRequest>(
            await employee.PutAsJsonAsync(planPath, planBody, Token)
        );
        Assert.Null(plan.EntryId);
        Assert.Null(plan.EntryHours);
        Assert.Equal(
            plan.Id,
            (
                await ReadAsync<ReportedOvertimeRequest>(
                    await employee.PutAsJsonAsync(planPath, planBody, Token)
                )
            ).Id
        );
        Assert.Empty(
            (await ReadAsync<TimeReportingMonth>(await employee.GetAsync(monthPath, Token))).Entries
        );
        Assert.DoesNotContain(await ReportingNoticesAsync(employee, organization.Slug), item =>
            item.Key.Kind == "time.advance-overtime-review" && item.Key.SubjectId == plan.Id
        );
        var decisionPath = $"{overtime}/requests/{plan.Id}/decision";
        var decision = new DecideOvertime(
            OvertimeStatus.Approved,
            plan.Version,
            "Deployment approved."
        );
        using var selfDecision = await employee.PostAsJsonAsync(decisionPath, decision, Token);
        Assert.Equal(HttpStatusCode.NotFound, selfDecision.StatusCode);
        Assert.Empty(
            await ReadAsync<ReportedOvertimeRequest[]>(
                await employee.GetAsync(approvalsPath, Token)
            )
        );
        var awaitingReassignment = Assert.Single(
            (await ReadAsync<OvertimeWeek>(await employee.GetAsync(weekPath, Token))).Requests,
            item => item.Id == plan.Id
        );
        Assert.True(awaitingReassignment.AwaitsApproverReassignment);
        var reassignmentNotice = Assert.Single(
            await ReportingNoticesAsync(employee, organization.Slug),
            item => item.Key.Kind == "time.overtime-approver-reassignment"
        );
        Assert.Equal(project.Id, reassignmentNotice.Key.SubjectId);
        Assert.Equal(WorkflowNoticePortal.Projects, reassignmentNotice.Portal);
        Assert.Equal($"/projects/{project.Id:D}", reassignmentNotice.Path);
        Assert.Equal(awaitingReassignment.RequestedAt, reassignmentNotice.ActivityAt);
        Assert.DoesNotContain(await ReportingNoticesAsync(approver, organization.Slug), item =>
            item.Key.Kind == "time.overtime-approver-reassignment"
        );

        await catalogue.ConfigureOvertimeApproverAsync(
            project.Id,
            new(approverPerson.Id, employeePerson.Id),
            Token
        );
        Assert.False(
            Assert
                .Single(
                    (
                        await ReadAsync<OvertimeWeek>(await employee.GetAsync(weekPath, Token))
                    ).Requests,
                    item => item.Id == plan.Id
                )
                .AwaitsApproverReassignment
        );
        Assert.DoesNotContain(await ReportingNoticesAsync(employee, organization.Slug), item =>
            item.Key.Kind == "time.overtime-approver-reassignment"
        );
        Assert.Equal(
            plan.Id,
            Assert
                .Single(
                    await ReadAsync<ReportedOvertimeRequest[]>(
                        await approver.GetAsync(approvalsPath, Token)
                    )
                )
                .Id
        );
        Assert.Contains(await ReportingNoticesAsync(approver, organization.Slug), item =>
            item.Key.Kind == "time.advance-overtime-review" && item.Key.SubjectId == plan.Id
        );
        using var ordinaryReviewer = await employee.PostAsJsonAsync(decisionPath, decision, Token);
        Assert.Equal(HttpStatusCode.NotFound, ordinaryReviewer.StatusCode);
        using var missingReason = await approver.PostAsJsonAsync(
            decisionPath,
            new DecideOvertime(OvertimeStatus.Refused, plan.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, missingReason.StatusCode);
        var approved = await ReadAsync<ReportedOvertimeRequest>(
            await approver.PostAsJsonAsync(decisionPath, decision, Token)
        );
        Assert.Equal(OvertimeStatus.Approved, approved.Status);

        var refusedPlan = await ReadAsync<ReportedOvertimeRequest>(
            await employee.PutAsJsonAsync(
                $"{overtime}/advance-requests/{Guid.NewGuid()}",
                planBody with
                {
                    Description = "Separate maintenance.",
                },
                Token
            )
        );
        var refused = await ReadAsync<ReportedOvertimeRequest>(
            await approver.PostAsJsonAsync(
                $"{overtime}/requests/{refusedPlan.Id}/decision",
                new DecideOvertime(
                    OvertimeStatus.Refused,
                    refusedPlan.Version,
                    "Schedule changed."
                ),
                Token
            )
        );
        Assert.Equal(OvertimeStatus.Refused, refused.Status);
        var unusedPlan = await ReadAsync<ReportedOvertimeRequest>(
            await employee.PutAsJsonAsync(
                $"{overtime}/advance-requests/{Guid.NewGuid()}",
                planBody with
                {
                    WorkDate = workDate.AddDays(1),
                },
                Token
            )
        );
        Assert.Equal(OvertimeStatus.Pending, unusedPlan.Status);

        clock.Now = clock.Now.AddDays(2);
        var matching = await ReportAsync(workDate, 23);
        await ReportAsync(workDate.AddDays(1), 22);
        var week = await ReadAsync<OvertimeWeek>(await employee.GetAsync(weekPath, Token));
        Assert.Equal(45, week.ActualWorkedHours);
        Assert.Equal(5, week.UnrequestedHours);
        var matchingCandidate = Assert.Single(week.Candidates, item => item.EntryId == matching.Id);
        Assert.Equal(4, Assert.Single(matchingCandidate.AdvanceApprovals).AvailableHours);
        Assert.Empty(
            Assert.Single(week.Candidates, item => item.EntryId != matching.Id).AdvanceApprovals
        );

        var actualBody = new RequestActualOvertime(
            matching.Id,
            matching.Version,
            4,
            AdvanceRequestId: approved.Id
        );
        var actualPath = $"{overtime}/requests/{Guid.NewGuid()}";
        using var excessive = await employee.PutAsJsonAsync(
            actualPath,
            actualBody with
            {
                Hours = 5,
            },
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, excessive.StatusCode);
        var applied = await ReadAsync<ReportedOvertimeRequest>(
            await employee.PutAsJsonAsync(actualPath, actualBody, Token)
        );
        Assert.Equal(plan.Id, applied.AdvanceRequestId);
        Assert.Equal(OvertimeStatus.Approved, applied.Status);
        Assert.Equal(approved.DecidedAt, applied.DecidedAt);
        Assert.Equal(
            applied.Id,
            (
                await ReadAsync<ReportedOvertimeRequest>(
                    await employee.PutAsJsonAsync(actualPath, actualBody, Token)
                )
            ).Id
        );

        using var doubleUse = await employee.PutAsJsonAsync(
            $"{overtime}/requests/{Guid.NewGuid()}",
            actualBody with
            {
                Hours = 1,
            },
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, doubleUse.StatusCode);
        var remaining = await ReadAsync<OvertimeWeek>(await employee.GetAsync(weekPath, Token));
        Assert.Equal(1, remaining.UnrequestedHours);
        Assert.All(remaining.Candidates, candidate => Assert.Empty(candidate.AdvanceApprovals));
        var reported = await ReadAsync<TimeReportingMonth>(
            await employee.GetAsync(monthPath, Token)
        );
        var unchanged = Assert.Single(reported.Entries, entry => entry.Id == matching.Id);
        Assert.Equal(WorkEntryStatus.Submitted, unchanged.Status);
        Assert.Equal(23, unchanged.Hours);
        using var selfApproval = await employee.PostAsJsonAsync(
            $"{time}/reviews/{matching.Id}/approve",
            new ApproveTimeEntry(matching.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, selfApproval.StatusCode);
        var approvedEntry = await ReadAsync<TimeEntry>(
            await approver.PostAsJsonAsync(
                $"{time}/reviews/{matching.Id}/approve",
                new ApproveTimeEntry(matching.Version),
                Token
            )
        );
        Assert.Equal(WorkEntryStatus.Approved, approvedEntry.Status);

        var coverage = await ReadAsync<OrganizationReportingCoverage>(
            await employee.GetAsync($"{time}/coverage/people?period=Month&date=2026-09-29", Token)
        );
        var employeeCoverage = Assert.Single(coverage.People.Items, item =>
            item.PersonId == employeePerson.Id
        );
        Assert.False(
            Assert.IsType<ReportingMonthReadiness>(employeeCoverage.Readiness).HasPendingOvertime
        );

        HttpClient CreateClient(string subject, string? email = null)
        {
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

        async Task<TimeEntry> ReportAsync(DateOnly date, decimal hours)
        {
            var draft = await ReadAsync<TimeEntry>(
                await employee.PostAsJsonAsync(
                    $"{monthPath}/entries",
                    new CreateTimeEntry(date, project.Id, article.Id, hours, false),
                    Token
                )
            );
            return Assert.Single(
                await ReadAsync<TimeEntry[]>(
                    await employee.PostAsJsonAsync(
                        $"{monthPath}/submit",
                        new TimeEntryBatch([new(draft.Id, draft.Version)]),
                        Token
                    )
                )
            );
        }
    }
}
