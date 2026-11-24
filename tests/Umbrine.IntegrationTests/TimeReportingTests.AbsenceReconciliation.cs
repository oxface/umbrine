using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class TimeReportingTests
{
    [Fact]
    public async Task TimeReporting_ClosedSicknessCorrection_AppliesOnlyTheLatestRevisionWhenApproved()
    {
        var subject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(subject);
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Closed absence reconciliation", Token);
        await using var admin = fixture.Services(owner.Id, organization.Id);
        var person = await LinkPersonAsync(admin, owner.Id, owner.Id, "Riley Reporter");
        await admin
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner.Id, new(ProjectPermissions.ManageCatalogue, true, 0), Token);
        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var project = await catalogue.CreateProjectAsync(new("Internal absence", null), Token);
        var article = await catalogue.AddArticleAsync(project.Id, new("Sickness"), Token);

        using var client = fixture.Client(subject);
        await SetCsrfAsync(client);
        var organizationPath = $"/api/organizations/{organization.Slug}";
        var time = $"{organizationPath}/time-reporting";
        await GrantAsync(TimeReportingPermissions.ManageSettings);
        await GrantAsync(TimeReportingPermissions.ViewCoverage);
        await GrantAsync(TimeReportingPermissions.CloseMonths);
        await ReadAsync<TimeReportingSettings>(
            await client.PutAsJsonAsync(
                $"{time}/settings",
                new SaveTimeReportingSettings(
                    0,
                    [],
                    [new(AbsenceReportingCategory.Sickness, project.Id, article.Id)],
                    0
                ),
                Token
            )
        );
        var originalMonth = new DateOnly(2026, 3, 1);
        var workDate = new DateOnly(2026, 3, 2);
        var postingMonth = (
            await ReadAsync<TimeReportingMonth>(
                await client.GetAsync($"{time}/months/current", Token)
            )
        ).Month;
        var absence = await ReadAsync<AbsenceDetail>(
            await client.PostAsJsonAsync(
                $"{organizationPath}/personnel/people/{person.Slug}/absences/sickness",
                new ReportSickness(new(workDate, workDate, 8), true),
                Token
            )
        );
        var openCorrection = await CorrectAsync(absence, 7);
        Assert.Equal(7, Assert.Single((await MonthAsync(originalMonth)).Entries).Hours);
        Assert.Empty((await ProposalsAsync()).Items);
        var closing = await ReadAsync<ReportingMonthClosing>(
            await client.PostAsJsonAsync(
                ClosePath(originalMonth),
                new CloseReportingMonth(false),
                Token
            )
        );

        var firstRevision = await CorrectAsync(openCorrection, 5);
        var first = Assert.Single((await ProposalsAsync()).Items);
        Assert.Equal(-2, Assert.Single(first.Changes).Hours);
        var latestRevision = await CorrectAsync(firstRevision, 3);
        var latest = Assert.Single(
            (await ProposalsAsync()).Items,
            item => item.Status == AbsenceReconciliationStatus.Pending
        );
        Assert.Equal(latestRevision.Version, latest.SourceVersion);
        Assert.Equal(originalMonth, latest.OriginalMonth);
        Assert.Equal(postingMonth, latest.ReportingMonth);
        Assert.Equal(workDate, Assert.Single(latest.Changes).WorkDate);
        Assert.Equal(-4, Assert.Single(latest.Changes).Hours);
        Assert.Equal(
            WorkEntryStatus.AbsenceAdjustmentPending,
            Assert.Single((await MonthAsync(postingMonth)).Entries).Status
        );
        Assert.Equal(
            AbsenceReconciliationStatus.Superseded,
            (await ProposalsAsync()).Items.Single(item => item.Id == first.Id).Status
        );
        var frozen = await MonthAsync(originalMonth);
        Assert.Equal(7, Assert.Single(frozen.Entries).Hours);
        Assert.Equal(closing, frozen.Closing);

        var overtime = $"{time}/overtime/weeks/{workDate:yyyy-MM-dd}";
        Assert.Equal(
            7,
            (
                await ReadAsync<OvertimeWeek>(await client.GetAsync(overtime, Token))
            ).AcceptedAbsenceHours
        );
        using var denied = await ApproveAsync(latest);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        using var blocked = await client.PostAsJsonAsync(
            ClosePath(postingMonth),
            new CloseReportingMonth(false),
            Token
        );
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);

        await GrantAsync(TimeReportingPermissions.ApproveAbsenceAdjustments);
        using var stale = await ApproveAsync(first);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        var approved = await ReadAsync<AbsenceReconciliationProposal>(await ApproveAsync(latest));
        Assert.Equal(AbsenceReconciliationStatus.Applied, approved.Status);
        Assert.Equal(owner.Id, approved.ApprovedByUserId);
        var posted = Assert.Single((await MonthAsync(postingMonth)).Entries);
        Assert.Equal(-4, posted.Hours);
        Assert.Equal(WorkEntryStatus.AbsenceAdjustmentApplied, posted.Status);
        Assert.Equal(workDate, posted.WorkDate);
        Assert.Equal(absence.Id, posted.AbsenceSource!.AbsenceId);
        Assert.Equal(
            3,
            (
                await ReadAsync<OvertimeWeek>(await client.GetAsync(overtime, Token))
            ).AcceptedAbsenceHours
        );
        Assert.Equal(7, Assert.Single((await MonthAsync(originalMonth)).Entries).Hours);

        var reportingCoverage = await ReadAsync<OwnReportingCoverage>(
            await client.GetAsync(
                $"{time}/coverage/my?period=Month&date={postingMonth:yyyy-MM-dd}",
                Token
            )
        );
        Assert.Equal(0, reportingCoverage.Coverage.AcceptedAbsenceHours);
        await ReadAsync<ReportingMonthClosing>(
            await client.PostAsJsonAsync(
                ClosePath(postingMonth),
                new CloseReportingMonth(false),
                Token
            )
        );
        Assert.True(Assert.Single((await MonthAsync(postingMonth)).Entries).IsInClosedMonth);

        string ClosePath(DateOnly month) =>
            $"{time}/coverage/people/{person.Id}/months/{month:yyyy-MM-dd}/close";

        async Task GrantAsync(string permission) =>
            await ReadAsync<BusinessPermissionGrant>(
                await client.PutAsJsonAsync(
                    $"{organizationPath}/business-grants/{owner.Id}",
                    new ChangeBusinessGrant(permission, true, 0),
                    Token
                )
            );

        async Task<AbsenceDetail> CorrectAsync(AbsenceDetail current, decimal hours) =>
            await ReadAsync<AbsenceDetail>(
                await client.PutAsJsonAsync(
                    $"{organizationPath}/personnel/absences/{current.Id}/sickness",
                    new CorrectSickness(new(workDate, workDate, hours), true, current.Version),
                    Token
                )
            );

        async Task<TimeReportingMonth> MonthAsync(DateOnly month) =>
            await ReadAsync<TimeReportingMonth>(
                await client.GetAsync($"{time}/months/{month:yyyy-MM-dd}", Token)
            );

        async Task<PagedResult<AbsenceReconciliationProposal>> ProposalsAsync() =>
            await ReadAsync<PagedResult<AbsenceReconciliationProposal>>(
                await client.GetAsync($"{time}/absence-adjustments", Token)
            );

        Task<HttpResponseMessage> ApproveAsync(AbsenceReconciliationProposal proposal) =>
            client.PostAsJsonAsync(
                $"{time}/absence-adjustments/{proposal.Id}/approve",
                new ApproveAbsenceReconciliation(proposal.Version),
                Token
            );
    }
}
