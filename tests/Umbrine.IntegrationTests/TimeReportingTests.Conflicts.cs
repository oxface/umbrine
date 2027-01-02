using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting;
using Umbrine.TimeReporting.Contracts;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.IntegrationTests;

// Every save here has passed its version check before the other window changes the row, so only the
// database can refuse it.
public sealed partial class TimeReportingTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DraftAssistant_ConversationChangedDuringTheModelCall_KeepsTheOtherTurn(
        bool hasConversation
    )
    {
        var team = await CreateConflictTeamAsync();
        await using var employee = ServicesWithTimeReporting(team.Employee, team.Organization);
        await using var otherWindow = ServicesWithTimeReporting(team.Employee, team.Organization);
        var drafting = employee.GetRequiredService<ITimeEntryDrafting>();
        var request = new DraftTimeEntries("Losing turn", null, false);
        if (hasConversation)
        {
            var first = await drafting.SendAsync(team.Month, request, Token);
            request = request with { ExpectedVersion = first.Conversation!.Version };
        }

        TimeEntryDraftConversation? winner = null;
        fixture.InferenceClients.BeforeResponse = async token =>
        {
            fixture.InferenceClients.BeforeResponse = null;
            winner = (
                await otherWindow
                    .GetRequiredService<ITimeEntryDrafting>()
                    .SendAsync(team.Month, request with { Instruction = "Winning turn" }, token)
            ).Conversation;
        };
        try
        {
            await Assert.ThrowsAsync<TimeEntryDraftConflictException>(() =>
                drafting.SendAsync(team.Month, request, Token)
            );
        }
        finally
        {
            fixture.InferenceClients.BeforeResponse = null;
        }

        var stored = await ReadDraftConversationAsync(team);
        Assert.NotNull(winner);
        Assert.Equal("Winning turn", stored.Turns[^1].Instruction);
        Assert.Equal(winner.Version, stored.Version);
        Assert.Equal(winner.Turns.Count, stored.Turns.Count);
    }

    [Fact]
    public async Task DraftAssistant_ProposalChangedBeforeTheDiscardIsSaved_KeepsTheProposal()
    {
        var team = await CreateConflictTeamAsync();
        var beforeSave = new BeforeNextSave();
        await using var employee = ServicesWithTimeReporting(
            team.Employee,
            team.Organization,
            beforeSave
        );
        await using var otherWindow = ServicesWithTimeReporting(team.Employee, team.Organization);
        var drafting = employee.GetRequiredService<ITimeEntryDrafting>();
        var first = await drafting.SendAsync(team.Month, new("First turn", null, false), Token);
        var version = first.Conversation!.Version;
        beforeSave.Action = () =>
            otherWindow
                .GetRequiredService<ITimeEntryDrafting>()
                .SendAsync(team.Month, new("Winning turn", version, false), Token);

        await Assert.ThrowsAsync<TimeEntryDraftConflictException>(() =>
            drafting.DiscardAsync(team.Month, new(version), Token)
        );

        var stored = await ReadDraftConversationAsync(team);
        Assert.Equal(version + 1, stored.Version);
        Assert.Equal("Winning turn", stored.Turns[^1].Instruction);
        Assert.NotNull(stored.Proposal);
    }

    [Fact]
    public async Task Overtime_DecidedBeforeAnotherDecisionIsSaved_KeepsTheFirstDecision()
    {
        var team = await CreateConflictTeamAsync();
        var beforeSave = new BeforeNextSave();
        await using var employee = ServicesWithTimeReporting(team.Employee, team.Organization);
        await using var approver = ServicesWithTimeReporting(
            team.Approver,
            team.Organization,
            beforeSave
        );
        await using var otherWindow = ServicesWithTimeReporting(team.Approver, team.Organization);
        var requested = await employee
            .GetRequiredService<ITimeReporting>()
            .RequestAdvanceOvertimeAsync(
                Guid.NewGuid(),
                new(team.Project, team.Today.AddDays(1), 2),
                Token
            );
        beforeSave.Action = () =>
            otherWindow
                .GetRequiredService<ITimeReporting>()
                .DecideOvertimeAsync(
                    requested.Id,
                    new(OvertimeStatus.Refused, requested.Version, "Not agreed."),
                    Token
                );

        await Assert.ThrowsAsync<OvertimeConflictException>(() =>
            approver
                .GetRequiredService<ITimeReporting>()
                .DecideOvertimeAsync(
                    requested.Id,
                    new(OvertimeStatus.Approved, requested.Version),
                    Token
                )
        );

        await using var observer = ServicesWithTimeReporting(team.Employee, team.Organization);
        var week = await observer
            .GetRequiredService<ITimeReporting>()
            .GetMyOvertimeWeekAsync(requested.WorkDate, Token);
        var stored = Assert.Single(week.Requests);
        Assert.Equal(OvertimeStatus.Refused, stored.Status);
        Assert.Equal("Not agreed.", stored.DecisionReason);
        Assert.Equal(requested.Version + 1, stored.Version);
    }

    [Fact]
    public async Task ProvisionalWork_ConfirmedBeforeAnotherConfirmationIsSaved_IsConfirmedOnce()
    {
        var team = await CreateConflictTeamAsync();
        var beforeSave = new BeforeNextSave();
        await using var employee = ServicesWithTimeReporting(
            team.Employee,
            team.Organization,
            beforeSave
        );
        await using var otherWindow = ServicesWithTimeReporting(team.Employee, team.Organization);
        var reporting = employee.GetRequiredService<ITimeReporting>();
        var draft = await reporting.CreateDraftAsync(
            team.Month,
            new(team.Today, team.Project, team.Article, 2, true),
            Token
        );
        var submitted = Assert.Single(
            await reporting.SubmitEntriesAsync(
                team.Month,
                new([new(draft.Id, draft.Version)]),
                Token
            )
        );
        var batch = new TimeEntryBatch([new(submitted.Id, submitted.Version)]);
        TimeEntry? winner = null;
        beforeSave.Action = async () =>
            winner = Assert.Single(
                await otherWindow
                    .GetRequiredService<ITimeReporting>()
                    .ConfirmProvisionalWorkAsync(team.Month, batch, Token)
            );

        await Assert.ThrowsAsync<TimeEntryConflictException>(() =>
            reporting.ConfirmProvisionalWorkAsync(team.Month, batch, Token)
        );

        await using var observer = ServicesWithTimeReporting(team.Employee, team.Organization);
        var month = await observer
            .GetRequiredService<ITimeReporting>()
            .GetMyMonthAsync(team.Month, Token);
        var stored = Assert.Single(month.Entries);
        Assert.NotNull(winner);
        Assert.Equal(winner.Version, stored.Version);
        Assert.Single(stored.History, item => item.Action == WorkEntryAction.ProvisionalConfirmed);
    }

    /// <summary>An employee and an approver on the project Atlas, which the model fixture proposes.</summary>
    private async Task<ConflictTeam> CreateConflictTeamAsync()
    {
        var employee = await fixture.Account(Guid.NewGuid().ToString());
        var approver = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(employee.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Overlapping saves", Token);
        await using var admin = fixture.Services(employee.Id, organization.Id);
        await AdmitReviewerAsync(admin, approver.Id);
        var employeePerson = await LinkPersonAsync(
            admin,
            employee.Id,
            employee.Id,
            "Riley Employee"
        );
        var approverPerson = await LinkPersonAsync(
            admin,
            employee.Id,
            approver.Id,
            "Taylor Approver"
        );
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                ProjectPermissions.ManageCatalogue,
                ProjectPermissions.ManageAssignments,
            }
        )
            await grants.ChangeAsync(employee.Id, new(permission, true, 0), Token);

        await fixture.SetInferenceLimit(organization.Id.ToString("D"), 1000, 100000000);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var project = await catalogue.CreateProjectAsync(new("Atlas", null), Token);
        var article = await catalogue.AddArticleAsync(project.Id, new("Testing"), Token);
        await catalogue.ConfigureTimeReportReviewerAsync(
            project.Id,
            new(approverPerson.Id, null),
            Token
        );
        await catalogue.ConfigureOvertimeApproverAsync(
            project.Id,
            new(approverPerson.Id, null),
            Token
        );
        await admin
            .GetRequiredService<IProjectAssignments>()
            .CreateAssignmentAsync(
                project.Id,
                new(employeePerson.Id, "Developer", today.AddDays(-1), null),
                Token
            );

        return new(
            organization.Id,
            employee.Id,
            approver.Id,
            project.Id,
            article.Id,
            today,
            new(today.Year, today.Month, 1)
        );
    }

    private async Task<TimeEntryDraftConversation> ReadDraftConversationAsync(ConflictTeam team)
    {
        await using var observer = ServicesWithTimeReporting(team.Employee, team.Organization);
        var workspace = await observer
            .GetRequiredService<ITimeEntryDrafting>()
            .GetAsync(team.Month, Token);
        return Assert.IsType<TimeEntryDraftConversation>(workspace.Conversation);
    }

    private ServiceProvider ServicesWithTimeReporting(
        Guid user,
        Guid organization,
        BeforeNextSave beforeSave
    ) => fixture.Services(user, organization, configureServices: services =>
        {
            services.AddTimeReportingModule(fixture.ConnectionString);
            services.ConfigureDbContext<TimeReportingDbContext>(options =>
                options.AddInterceptors(beforeSave)
            );
        });

    private sealed record ConflictTeam(
        Guid Organization,
        Guid Employee,
        Guid Approver,
        Guid Project,
        Guid Article,
        DateOnly Today,
        DateOnly Month
    );

    /// <summary>Runs an action once, after the next save has read and before it writes.</summary>
    private sealed class BeforeNextSave : SaveChangesInterceptor
    {
        internal Func<Task>? Action { get; set; }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default
        )
        {
            if (Action is { } action)
            {
                Action = null;
                await action();
            }

            return result;
        }
    }
}
