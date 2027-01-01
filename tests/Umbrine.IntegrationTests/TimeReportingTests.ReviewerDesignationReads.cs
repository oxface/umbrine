using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.Server.Notifications;
using Umbrine.TimeReporting;
using Umbrine.TimeReporting.Contracts;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.IntegrationTests;

public sealed partial class TimeReportingTests
{
    private const string DesignationKind = "time.review-designation";

    [Fact]
    public async Task Unit_ListingReviewerDesignationNotices_LoadsOnlySoleReviewersEntriesInTheirProjects()
    {
        await using var scenario = await StartDesignationScenarioAsync("Designation listing reads");

        var notices = await scenario.ListDesignationNoticesAsync();

        // A reviewer's later entry in another reviewer's project neither blocks nor redates it.
        Assert.Equal(
            new Dictionary<Guid, DateTimeOffset>
            {
                [scenario.Atlas] = scenario.SubmittedAt,
                [scenario.Cobalt] = scenario.SubmittedAt,
            },
            notices.ToDictionary(notice => notice.Key.SubjectId, notice => notice.ActivityAt)
        );

        // Morgan in Atlas, Casey in Cobalt, and Morgan's entry in Cobalt that one query also matches.
        Assert.Equal([3], scenario.EntryReads.Rows);
    }

    [Fact]
    public async Task Unit_FindingOneReviewerDesignationNotice_AgreesWithTheListingAndLoadsOnlyItsProject()
    {
        await using var scenario = await StartDesignationScenarioAsync("Designation check reads");
        var listed = await scenario.ListDesignationNoticesAsync();
        Assert.Equal(2, listed.Length);

        foreach (var notice in listed)
        {
            scenario.EntryReads.Rows.Clear();

            Assert.Equal(notice, await scenario.Source.FindCurrentAsync(notice.Key, Token));
            Assert.Equal([1], scenario.EntryReads.Rows);
        }

        var atlas = listed.Single(notice => notice.Key.SubjectId == scenario.Atlas).Key;
        Assert.Null(
            await scenario.Source.FindCurrentAsync(
                atlas with
                {
                    Occurrence = atlas.Occurrence + 1,
                },
                Token
            )
        );

        // Boreal has two reviewers, so its entries are not read at all.
        scenario.EntryReads.Rows.Clear();
        Assert.Null(
            await scenario.Source.FindCurrentAsync(
                atlas with
                {
                    SubjectId = scenario.Boreal,
                },
                Token
            )
        );
        Assert.Empty(scenario.EntryReads.Rows);

        // Casey reviews time but does not manage the catalogue.
        var reviewerSource = ReportingNoticeSource(scenario.Reviewer);
        var reviews = await reviewerSource.ListCurrentAsync(Token);
        Assert.Contains(reviews, notice => notice.Key.Kind == TimeReportingNoticeKinds.Review);
        Assert.DoesNotContain(reviews, notice => notice.Key.Kind == DesignationKind);
        Assert.Null(await reviewerSource.FindCurrentAsync(atlas, Token));
        foreach (var notice in reviews)
            Assert.Equal(notice, await reviewerSource.FindCurrentAsync(notice.Key, Token));
    }

    [Fact]
    public async Task Unit_ReviewerDesignationEmail_NoticeChangedAfterItsClaim_IsSentOnlyWhileUnchanged()
    {
        await using var scenario = await StartDesignationScenarioAsync("Designation email check");
        var catalogue = scenario.Manager.GetRequiredService<IProjectCatalogue>();
        var receipts = new ChangingReceipts(
            scenario.Manager.GetRequiredService<IWorkflowNoticeReceipts>()
        );

        // Atlas gets another reviewer after its email is claimed; Cobalt stays blocked.
        var cleared = await AtlasKeyAsync();
        receipts.AfterClaim = key => key == cleared ? AddSubstituteAsync() : Task.CompletedTask;
        Assert.Equal([scenario.Cobalt], await DeliverAsync());
        Assert.False(await WasEmailedAsync(cleared));

        // Atlas is unblocked and blocked again after the claim, which starts another occurrence.
        await RemoveSubstituteAsync();
        var replaced = await AtlasKeyAsync();
        Assert.NotEqual(cleared, replaced);
        receipts.AfterClaim = async _ =>
        {
            await AddSubstituteAsync();
            await RemoveSubstituteAsync();
        };
        Assert.Empty(await DeliverAsync());
        Assert.False(await WasEmailedAsync(replaced));

        receipts.AfterClaim = null;
        var unchanged = await AtlasKeyAsync();
        Assert.NotEqual(replaced, unchanged);
        scenario.EntryReads.Rows.Clear();
        Assert.Equal([scenario.Atlas], await DeliverAsync());
        Assert.True(await WasEmailedAsync(unchanged));

        // The listing reads both blocked projects, the check before the email only Atlas.
        Assert.Equal([3, 1], scenario.EntryReads.Rows);
        Assert.Empty(await DeliverAsync());

        async Task<WorkflowNoticeKey> AtlasKeyAsync() =>
            (await scenario.ListDesignationNoticesAsync())
                .Single(notice => notice.Key.SubjectId == scenario.Atlas)
                .Key;

        Task AddSubstituteAsync() =>
            catalogue.ConfigureTimeReportReviewerAsync(
                scenario.Atlas,
                new(scenario.MorganPerson, scenario.MorganPerson, scenario.CaseyPerson),
                Token
            );

        Task RemoveSubstituteAsync() =>
            catalogue.ConfigureTimeReportReviewerAsync(
                scenario.Atlas,
                new(scenario.MorganPerson, scenario.MorganPerson, null, scenario.CaseyPerson),
                Token
            );

        async Task<bool> WasEmailedAsync(WorkflowNoticeKey key) =>
            (await receipts.ListCurrentAsync([key.SubjectId], Token)).Any(receipt =>
                receipt.Key == key && receipt.WasEmailed
            );

        async Task<Guid[]> DeliverAsync()
        {
            var sent = new List<Guid>();
            await new WorkflowNotices(
                [scenario.Source],
                receipts,
                NullLogger<WorkflowNotices>.Instance
            ).DeliverAsync(
                (_, _, _, text, _) =>
                {
                    sent.Add(
                        new[] { scenario.Atlas, scenario.Boreal, scenario.Cobalt }.Single(project =>
                            text.Contains($"/projects/{project:D}", StringComparison.Ordinal)
                        )
                    );

                    return Task.FromResult(true);
                },
                new() { ProjectsOrigin = "https://projects.example.test" },
                scenario.Organization,
                scenario.ManagerId,
                scenario.Manager.GetRequiredService<INotificationAudience>(),
                Token
            );

            return [.. sent];
        }
    }

    /// <summary>
    /// Submits work in Atlas and Cobalt, each with a sole reviewer, and in Boreal, which has two.
    /// </summary>
    private async Task<DesignationScenario> StartDesignationScenarioAsync(string name)
    {
        var manager = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(manager.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync(name, Token);
        var audience = global.GetRequiredService<INotificationAudience>();
        await audience.RecordVerifiedEmailAsync(manager.Id, $"{manager.Id:N}@example.test", Token);
        var target = Assert.IsType<NotificationEmailTarget>(
            await audience.FindEmailTargetAsync(organization.Id, manager.Id, Token)
        );
        var submittedAt = target.EmailSince.AddHours(1);
        submittedAt = submittedAt.AddTicks(-(submittedAt.UtcTicks % TimeSpan.TicksPerSecond));
        var clock = new ReportingTestClock(submittedAt);

        await using var setup = fixture.Services(manager.Id, organization.Id, clock: clock);
        var morgan = await AddReporterAsync("Morgan Reviewer");
        var casey = await AddReporterAsync("Casey Reviewer");
        var riley = await AddReporterAsync("Riley Colleague");
        var grants = setup.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                ProjectPermissions.ManageCatalogue,
                ProjectPermissions.ManageAssignments,
            }
        )
            await grants.ChangeAsync(manager.Id, new(permission, true, 0), Token);

        var month = new DateOnly(submittedAt.Year, submittedAt.Month, 1).AddMonths(-1);
        var atlas = await AddProjectAsync("Atlas", morgan, null);
        var boreal = await AddProjectAsync("Boreal", morgan, casey);
        var cobalt = await AddProjectAsync("Cobalt", casey, null);

        await SubmitAsync(riley, atlas, 1, 2, 3);
        await SubmitAsync(morgan, atlas, 4);
        await SubmitAsync(morgan, boreal, 5, 6);
        await SubmitAsync(casey, cobalt, 7);
        clock.Now = submittedAt.AddMinutes(1);
        await SubmitAsync(morgan, cobalt, 8);

        var reads = new EntryReadRecorder();

        return new(
            ReportingServices(manager.Id, reads),
            ReportingServices(casey.User, null),
            reads,
            new(organization.Id, organization.Slug, organization.Name),
            manager.Id,
            submittedAt,
            atlas.Id,
            boreal.Id,
            cobalt.Id,
            morgan.Person,
            casey.Person
        );

        async Task<(Guid User, Guid Person)> AddReporterAsync(string personName)
        {
            var account = await fixture.Account(Guid.NewGuid().ToString());
            await AdmitReviewerAsync(setup, account.Id);
            var person = await LinkPersonAsync(setup, manager.Id, account.Id, personName);

            return (account.Id, person.Id);
        }

        async Task<(Guid Id, Guid Article)> AddProjectAsync(
            string projectName,
            (Guid User, Guid Person) reviewer,
            (Guid User, Guid Person)? substitute
        )
        {
            var catalogue = setup.GetRequiredService<IProjectCatalogue>();
            var project = await catalogue.CreateProjectAsync(new(projectName, null), Token);
            var article = await catalogue.AddArticleAsync(project.Id, new("Development"), Token);
            await catalogue.ConfigureTimeReportReviewerAsync(
                project.Id,
                new(reviewer.Person, null, substitute?.Person),
                Token
            );
            foreach (var (_, person) in new[] { morgan, casey, riley })
                await setup
                    .GetRequiredService<IProjectAssignments>()
                    .CreateAssignmentAsync(
                        project.Id,
                        new(person, "Developer", month, null),
                        Token
                    );

            return (project.Id, article.Id);
        }

        async Task SubmitAsync(
            (Guid User, Guid Person) reporter,
            (Guid Id, Guid Article) project,
            params int[] days
        )
        {
            await using var services = ReportingServices(reporter.User, null);
            var reporting = services.GetRequiredService<ITimeReporting>();
            var drafts = new List<TimeEntryVersion>();
            foreach (var day in days)
            {
                var draft = await reporting.CreateDraftAsync(
                    month,
                    new(month.AddDays(day), project.Id, project.Article, 1, false),
                    Token
                );
                drafts.Add(new(draft.Id, draft.Version));
            }

            await reporting.SubmitEntriesAsync(month, new([.. drafts]), Token);
        }

        ServiceProvider ReportingServices(Guid user, EntryReadRecorder? recorder) =>
            fixture.Services(user, organization.Id, clock: clock, configureServices: services =>
            {
                services.AddTimeReportingModule(fixture.ConnectionString);
                if (recorder is not null)
                    services.ConfigureDbContext<TimeReportingDbContext>(options =>
                        options.AddInterceptors(recorder)
                    );
            });
    }

    private static IWorkflowNoticeSource ReportingNoticeSource(IServiceProvider services) =>
        services
            .GetServices<IWorkflowNoticeSource>()
            .Single(source =>
                source.GetType().Assembly == typeof(TimeReportingNoticeKinds).Assembly
            );

    private sealed record DesignationScenario(
        ServiceProvider Manager,
        ServiceProvider Reviewer,
        EntryReadRecorder EntryReads,
        NotificationOrganization Organization,
        Guid ManagerId,
        DateTimeOffset SubmittedAt,
        Guid Atlas,
        Guid Boreal,
        Guid Cobalt,
        Guid MorganPerson,
        Guid CaseyPerson
    ) : IAsyncDisposable
    {
        public IWorkflowNoticeSource Source => ReportingNoticeSource(Manager);

        public async Task<WorkflowNotice[]> ListDesignationNoticesAsync() =>
            (await Source.ListCurrentAsync(Token))
                .Where(notice => notice.Key.Kind == DesignationKind)
                .ToArray();

        public async ValueTask DisposeAsync()
        {
            await Manager.DisposeAsync();
            await Reviewer.DisposeAsync();
        }
    }

    /// <summary>Runs a change between the claim of an email and the check before it is sent.</summary>
    private sealed class ChangingReceipts(IWorkflowNoticeReceipts inner) : IWorkflowNoticeReceipts
    {
        public Func<WorkflowNoticeKey, Task>? AfterClaim { get; set; }

        public async Task<Guid?> ClaimEmailAsync(
            WorkflowNoticeKey key,
            CancellationToken cancellationToken
        )
        {
            var lease = await inner.ClaimEmailAsync(key, cancellationToken);
            if (lease is not null && AfterClaim is { } change)
                await change(key);

            return lease;
        }

        public Task<IReadOnlyList<WorkflowNoticeReceipt>> ListCurrentAsync(
            IReadOnlyCollection<Guid> subjectIds,
            CancellationToken cancellationToken
        ) => inner.ListCurrentAsync(subjectIds, cancellationToken);

        public Task MarkReadAsync(WorkflowNoticeKey key, CancellationToken cancellationToken) =>
            inner.MarkReadAsync(key, cancellationToken);

        public Task CompleteEmailAsync(
            WorkflowNoticeKey key,
            Guid lease,
            CancellationToken cancellationToken
        ) => inner.CompleteEmailAsync(key, lease, cancellationToken);
    }

    /// <summary>Counts the rows that each query over reported entries returns.</summary>
    private sealed class EntryReadRecorder : DbCommandInterceptor
    {
        public List<int> Rows { get; } = [];

        public override InterceptionResult DataReaderDisposing(
            DbCommand command,
            DataReaderDisposingEventData eventData,
            InterceptionResult result
        )
        {
            // The last read of a fully enumerated result finds no row.
            if (
                command.CommandText.Contains(
                    "FROM time_reporting.entries ",
                    StringComparison.Ordinal
                )
            )
                Rows.Add(eventData.ReadCount - 1);

            return result;
        }
    }
}
