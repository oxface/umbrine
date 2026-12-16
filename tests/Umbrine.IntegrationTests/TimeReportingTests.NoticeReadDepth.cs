using System.Data.Common;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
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
    public async Task Unit_ReviewerDesignationNotice_WithLargeUnrelatedBacklog_ReadsOnlyTheBlockedProjectAndReporter()
    {
        const int backlog = 15;
        await using var scenario = await StartDesignationScenarioAsync(
            "Bounded designation read",
            backlog
        );
        var reads = new EntryReadRecorder();
        await using var measured = fixture.Services(
            scenario.ManagerId,
            scenario.Organization.Id,
            clock: scenario.Clock,
            configureServices: services =>
            {
                services.AddTimeReportingModule(fixture.ConnectionString);
                services.ConfigureDbContext<TimeReportingDbContext>(options =>
                    options.AddInterceptors(reads)
                );
            }
        );
        var source = TimeReportingSource(measured);

        var notices = await source.ListCurrentAsync(Token);

        var notice = Assert.Single(notices, item => item.Key.Kind == DesignationKind);
        Assert.Equal(scenario.Atlas.Id, notice.Key.SubjectId);
        var submitted = Assert.Single(
            await SubmittedEntriesAsync(scenario, scenario.Reviewer, scenario.Atlas.Id)
        );
        Assert.Equal(
            submitted.History.Single(item => item.Action == WorkEntryAction.Submitted).ActedAt,
            notice.ActivityAt
        );
        AssertScopedEntryReads(reads, scenario.ReviewerPerson.Id, scenario.Atlas.Id);
        Assert.Contains(reads.From("time_reporting.entries"), read => read.Fields.Length > 1);

        reads.Clear();
        var found = await source.FindCurrentAsync(notice.Key, Token);

        Assert.Equal(notice, found);
        AssertScopedEntryReads(reads, scenario.ReviewerPerson.Id, scenario.Atlas.Id);
        Assert.Contains(reads.From("time_reporting.entries"), read => read.Fields.Length > 1);

        reads.Clear();
        Assert.Null(
            await source.FindCurrentAsync(
                notice.Key with
                {
                    Occurrence = notice.Key.Occurrence + 1,
                },
                Token
            )
        );
        Assert.Null(
            await source.FindCurrentAsync(notice.Key with { SubjectId = scenario.Boreal.Id }, Token)
        );
        AssertScopedEntryReads(
            reads,
            scenario.ReviewerPerson.Id,
            scenario.Atlas.Id,
            scenario.Boreal.Id
        );

        // Another kind of the same source answers through the full listing.
        var other = notices.Where(item => item.Key.Kind != DesignationKind).ToArray();
        foreach (var item in other)
            Assert.Equal(item, await source.FindCurrentAsync(item.Key, Token));
    }

    [Fact]
    public async Task Unit_ReviewerDesignationEmail_ChangedAfterClaim_SendsOnlyTheUnchangedOccurrenceOnce()
    {
        await using var scenario = await StartDesignationScenarioAsync(
            "Designation recheck after claim",
            backlog: 0
        );
        var receipts = new ClaimHookReceipts(
            scenario.Manager.GetRequiredService<IWorkflowNoticeReceipts>()
        );
        var source = new CountingNoticeSource(TimeReportingSource(scenario.Manager));
        var reviewer = scenario.ReviewerPerson.Id;
        var substitute = scenario.SubstitutePerson.Id;
        var catalogue = scenario.Owner.GetRequiredService<IProjectCatalogue>();

        Task AddSubstituteAsync() =>
            catalogue.ConfigureTimeReportReviewerAsync(
                scenario.Atlas.Id,
                new(reviewer, reviewer, substitute, null),
                Token
            );
        Task RemoveSubstituteAsync() =>
            catalogue.ConfigureTimeReportReviewerAsync(
                scenario.Atlas.Id,
                new(reviewer, reviewer, null, substitute),
                Token
            );
        async Task<WorkflowNotice> CurrentAsync() =>
            Assert.Single(await source.ListCurrentAsync(Token), item =>
                item.Key.Kind == DesignationKind
            );
        async Task<int> DeliverAsync()
        {
            source.Reset();

            return await DeliverNoticeSourceAsync(source, receipts, scenario);
        }

        // An eligible occurrence that is unchanged after the claim is sent once.
        var first = await CurrentAsync();
        Assert.Equal(1, await DeliverAsync());
        Assert.Equal(1, source.Lists);
        Assert.Equal([first.Key], source.Rechecked.ToArray());
        Assert.Equal(0, await DeliverAsync());
        Assert.Equal(1, source.Lists);
        Assert.Empty(source.Rechecked);

        // Revoked eligibility after the claim does not send and leaves no completed receipt.
        await AddSubstituteAsync();
        await RemoveSubstituteAsync();
        var revoked = await CurrentAsync();
        Assert.NotEqual(first.Key, revoked.Key);
        receipts.AfterClaim = AddSubstituteAsync;
        Assert.Equal(0, await DeliverAsync());
        receipts.AfterClaim = null;
        Assert.Equal(1, source.Lists);
        Assert.Equal([revoked.Key], source.Rechecked.ToArray());
        Assert.False(await WasEmailedAsync(receipts, revoked.Key));

        // A new blocking episode after the claim does not send the claimed occurrence.
        await RemoveSubstituteAsync();
        var claimed = await CurrentAsync();
        receipts.AfterClaim = async () =>
        {
            await AddSubstituteAsync();
            await RemoveSubstituteAsync();
        };
        Assert.Equal(0, await DeliverAsync());
        receipts.AfterClaim = null;
        Assert.Equal([claimed.Key], source.Rechecked.ToArray());
        Assert.False(await WasEmailedAsync(receipts, claimed.Key));
        var episode = await CurrentAsync();
        Assert.NotEqual(claimed.Key, episode.Key);

        Assert.Equal(1, await DeliverAsync());
        Assert.Equal([episode.Key], source.Rechecked.ToArray());
        Assert.True(await WasEmailedAsync(receipts, episode.Key));
        Assert.Equal(0, await DeliverAsync());
    }

    private static async Task<int> DeliverNoticeSourceAsync(
        IWorkflowNoticeSource source,
        IWorkflowNoticeReceipts receipts,
        DesignationScenario scenario
    )
    {
        var sent = 0;
        await new WorkflowNotices(
            [source],
            receipts,
            NullLogger<WorkflowNotices>.Instance
        ).DeliverAsync(
            (_, _, _, _, _) =>
            {
                sent++;

                return Task.FromResult(true);
            },
            new() { ProjectsOrigin = "https://projects.example.test" },
            new(scenario.Organization.Id, scenario.Organization.Slug, scenario.Organization.Name),
            scenario.ManagerId,
            scenario.Audience,
            Token
        );

        return sent;
    }

    private static async Task<bool> WasEmailedAsync(
        IWorkflowNoticeReceipts receipts,
        WorkflowNoticeKey key
    ) =>
        (await receipts.ListCurrentAsync([key.SubjectId], Token)).Any(item =>
            item.Key == key && item.WasEmailed
        );

    private static IWorkflowNoticeSource TimeReportingSource(IServiceProvider services) =>
        services
            .GetServices<IWorkflowNoticeSource>()
            .Single(source => source.GetType().Name == "TimeReportingOperations");

    private static void AssertScopedEntryReads(
        EntryReadRecorder reads,
        Guid reporter,
        params Guid[] projects
    ) =>
        Assert.All(reads.From("time_reporting.entries"), read =>
            Assert.True(
                // Only the distinct project identities may be read before narrowing; the
                // detailed read carries both an eligible project and the sole reviewer.
                read.Fields.Length == 1
                    || (
                        projects.Any(read.Parameters.Contains) && read.Parameters.Contains(reporter)
                    ),
                read.Sql
            )
        );

    private static async Task<TimeEntry[]> SubmittedEntriesAsync(
        DesignationScenario scenario,
        PersonDetail reporter,
        Guid projectId
    )
    {
        using var client = await ClientAsync(
            scenario.Application,
            scenario.ReporterSubjects[reporter.Id],
            scenario.ReporterEmails[reporter.Id]
        );
        var month = await ReadAsync<TimeReportingMonth>(
            await client.GetAsync(scenario.MonthPath, Token)
        );

        return month
            .Entries.Where(entry =>
                entry.Status == WorkEntryStatus.Submitted && entry.ProjectId == projectId
            )
            .ToArray();
    }

    private async Task<DesignationScenario> StartDesignationScenarioAsync(string name, int backlog)
    {
        var ownerSubject = Guid.NewGuid().ToString();
        var managerSubject = Guid.NewGuid().ToString();
        var reviewerSubject = Guid.NewGuid().ToString();
        var substituteSubject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(ownerSubject);
        var manager = await fixture.Account(managerSubject);
        var reviewer = await fixture.Account(reviewerSubject);
        var substitute = await fixture.Account(substituteSubject);
        var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync(name, Token);
        var setup = fixture.Services(owner.Id, organization.Id);
        var managerEmail = await AdmitReviewerAsync(setup, manager.Id);
        var reviewerEmail = await AdmitReviewerAsync(setup, reviewer.Id);
        var substituteEmail = await AdmitReviewerAsync(setup, substitute.Id);
        await setup.DisposeAsync();

        var audience = global.GetRequiredService<INotificationAudience>();
        await audience.RecordVerifiedEmailAsync(manager.Id, managerEmail, Token);
        var target = Assert.IsType<NotificationEmailTarget>(
            await audience.FindEmailTargetAsync(organization.Id, manager.Id, Token)
        );
        var cutoff = target.EmailSince.AddTicks(
            -(target.EmailSince.UtcTicks % TimeSpan.TicksPerSecond)
        );
        var clock = new ReportingTestClock(cutoff.AddHours(1));
        var ownerServices = fixture.Services(owner.Id, organization.Id, clock: clock);
        var managerServices = fixture.Services(
            manager.Id,
            organization.Id,
            clock: clock,
            configureServices: services => services.AddTimeReportingModule(fixture.ConnectionString)
        );
        var colleague = await LinkPersonAsync(ownerServices, owner.Id, owner.Id, "Riley Colleague");
        var reviewerPerson = await LinkPersonAsync(
            ownerServices,
            owner.Id,
            reviewer.Id,
            "Morgan Reviewer"
        );
        var substitutePerson = await LinkPersonAsync(
            ownerServices,
            owner.Id,
            substitute.Id,
            "Casey Substitute"
        );
        var grants = ownerServices.GetRequiredService<IBusinessPermissions>();
        foreach (
            var (user, permission) in new[]
            {
                (owner.Id, ProjectPermissions.ManageCatalogue),
                (owner.Id, ProjectPermissions.ManageAssignments),
                (manager.Id, ProjectPermissions.ManageCatalogue),
            }
        )
            await grants.ChangeAsync(user, new(permission, true, 0), Token);

        var today = DateOnly.FromDateTime(clock.Now.UtcDateTime);
        var month = new DateOnly(today.Year, today.Month, 1).AddMonths(-1);
        var catalogue = ownerServices.GetRequiredService<IProjectCatalogue>();
        var assignments = ownerServices.GetRequiredService<IProjectAssignments>();
        var atlas = await catalogue.CreateProjectAsync(new("Atlas", null), Token);
        var boreal = await catalogue.CreateProjectAsync(new("Boreal", null), Token);
        var atlasArticle = await catalogue.AddArticleAsync(atlas.Id, new("Development"), Token);
        var borealArticle = await catalogue.AddArticleAsync(boreal.Id, new("Testing"), Token);

        // Atlas can only be reviewed by its reporter; Boreal has two reviewers.
        await catalogue.ConfigureTimeReportReviewerAsync(
            atlas.Id,
            new(reviewerPerson.Id, null),
            Token
        );
        await catalogue.ConfigureTimeReportReviewerAsync(
            boreal.Id,
            new(substitutePerson.Id, null, colleague.Id),
            Token
        );
        foreach (var project in new[] { atlas.Id, boreal.Id })
        foreach (var person in new[] { reviewerPerson, colleague })
            await assignments.CreateAssignmentAsync(
                project,
                new(person.Id, "Developer", month, null),
                Token
            );

        var application = fixture.Application.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(clock))
        );
        var monthPath =
            $"/api/organizations/{organization.Slug}/time-reporting/months/{month:yyyy-MM-dd}";
        using var reviewerClient = await ClientAsync(application, reviewerSubject, reviewerEmail);
        using var colleagueClient = await ClientAsync(application, ownerSubject, null);

        // The reviewer's unrelated work in another project and a colleague's work in the
        // blocked project are the backlog; one entry is the reviewer's own blocked work.
        await SubmitEntriesAsync(
            reviewerClient,
            monthPath,
            Enumerable
                .Range(1, backlog)
                .Select(day => new CreateTimeEntry(
                    month.AddDays(day),
                    boreal.Id,
                    borealArticle.Id,
                    1,
                    false
                ))
                .Append(new(month.AddDays(20), atlas.Id, atlasArticle.Id, 1, false))
                .ToArray()
        );
        await SubmitEntriesAsync(
            colleagueClient,
            monthPath,
            Enumerable
                .Range(1, backlog)
                .Select(day => new CreateTimeEntry(
                    month.AddDays(day),
                    atlas.Id,
                    atlasArticle.Id,
                    1,
                    false
                ))
                .ToArray()
        );

        return new(
            global,
            ownerServices,
            managerServices,
            application,
            audience,
            organization,
            manager.Id,
            atlas,
            boreal,
            reviewerPerson,
            substitutePerson,
            clock,
            monthPath,
            new() { [reviewerPerson.Id] = reviewerSubject },
            new() { [reviewerPerson.Id] = reviewerEmail }
        );
    }

    private static async Task SubmitEntriesAsync(
        HttpClient client,
        string monthPath,
        CreateTimeEntry[] entries
    )
    {
        if (entries.Length == 0)
            return;

        var drafts = new List<TimeEntryVersion>();
        foreach (var entry in entries)
        {
            var draft = await ReadAsync<TimeEntry>(
                await client.PostAsJsonAsync($"{monthPath}/entries", entry, Token)
            );
            drafts.Add(new(draft.Id, draft.Version));
        }

        Assert.Equal(
            entries.Length,
            (
                await ReadAsync<TimeEntry[]>(
                    await client.PostAsJsonAsync(
                        $"{monthPath}/submit",
                        new TimeEntryBatch(drafts.ToArray()),
                        Token
                    )
                )
            ).Length
        );
    }

    private sealed class DesignationScenario(
        ServiceProvider global,
        ServiceProvider owner,
        ServiceProvider manager,
        WebApplicationFactory<Program> application,
        INotificationAudience audience,
        OrganizationSummary organization,
        Guid managerId,
        Project atlas,
        Project boreal,
        PersonDetail reviewerPerson,
        PersonDetail substitutePerson,
        ReportingTestClock clock,
        string monthPath,
        Dictionary<Guid, string> reporterSubjects,
        Dictionary<Guid, string> reporterEmails
    ) : IAsyncDisposable
    {
        public ServiceProvider Owner { get; } = owner;

        public ServiceProvider Manager { get; } = manager;

        public WebApplicationFactory<Program> Application { get; } = application;

        public INotificationAudience Audience { get; } = audience;

        public OrganizationSummary Organization { get; } = organization;

        public Guid ManagerId { get; } = managerId;

        public Project Atlas { get; } = atlas;

        public Project Boreal { get; } = boreal;

        public PersonDetail ReviewerPerson { get; } = reviewerPerson;

        public PersonDetail SubstitutePerson { get; } = substitutePerson;

        public PersonDetail Reviewer => ReviewerPerson;

        public ReportingTestClock Clock { get; } = clock;

        public string MonthPath { get; } = monthPath;

        public Dictionary<Guid, string> ReporterSubjects { get; } = reporterSubjects;

        public Dictionary<Guid, string> ReporterEmails { get; } = reporterEmails;

        public async ValueTask DisposeAsync()
        {
            await Manager.DisposeAsync();
            await Owner.DisposeAsync();
            await global.DisposeAsync();
            await Application.DisposeAsync();
        }
    }

    private sealed class CountingNoticeSource(IWorkflowNoticeSource inner) : IWorkflowNoticeSource
    {
        public int Lists { get; private set; }

        public List<WorkflowNoticeKey> Rechecked { get; } = [];

        public void Reset()
        {
            Lists = 0;
            Rechecked.Clear();
        }

        public Task<IReadOnlyList<WorkflowNotice>> ListCurrentAsync(
            CancellationToken cancellationToken
        )
        {
            Lists++;

            return inner.ListCurrentAsync(cancellationToken);
        }

        public Task<WorkflowNotice?> FindCurrentAsync(
            WorkflowNoticeKey key,
            CancellationToken cancellationToken
        )
        {
            Rechecked.Add(key);

            return inner.FindCurrentAsync(key, cancellationToken);
        }
    }

    private sealed class ClaimHookReceipts(IWorkflowNoticeReceipts inner) : IWorkflowNoticeReceipts
    {
        public Func<Task>? AfterClaim { get; set; }

        public Task<IReadOnlyList<WorkflowNoticeReceipt>> ListCurrentAsync(
            IReadOnlyCollection<Guid> subjectIds,
            CancellationToken cancellationToken
        ) => inner.ListCurrentAsync(subjectIds, cancellationToken);

        public Task MarkReadAsync(WorkflowNoticeKey key, CancellationToken cancellationToken) =>
            inner.MarkReadAsync(key, cancellationToken);

        public async Task<Guid?> ClaimEmailAsync(
            WorkflowNoticeKey key,
            CancellationToken cancellationToken
        )
        {
            var lease = await inner.ClaimEmailAsync(key, cancellationToken);
            if (lease is not null && AfterClaim is { } change)
                await change();

            return lease;
        }

        public Task CompleteEmailAsync(
            WorkflowNoticeKey key,
            Guid lease,
            CancellationToken cancellationToken
        ) => inner.CompleteEmailAsync(key, lease, cancellationToken);
    }

    private sealed record EntryRead(string Sql, Guid[] Parameters, string[] Fields);

    private sealed class EntryReadRecorder : DbCommandInterceptor
    {
        private readonly List<EntryRead> reads = [];

        public IEnumerable<EntryRead> From(string relation) =>
            reads.Where(read => read.Sql.Contains($"{relation} ", StringComparison.Ordinal));

        public void Clear() => reads.Clear();

        public override ValueTask<DbDataReader> ReaderExecutedAsync(
            DbCommand command,
            CommandExecutedEventData eventData,
            DbDataReader result,
            CancellationToken cancellationToken = default
        )
        {
            reads.Add(
                new(
                    command.CommandText,
                    command
                        .Parameters.Cast<DbParameter>()
                        .SelectMany(parameter =>
                            parameter.Value switch
                            {
                                Guid value => [value],
                                Guid[] values => values,
                                _ => Array.Empty<Guid>(),
                            }
                        )
                        .ToArray(),
                    Enumerable.Range(0, result.FieldCount).Select(result.GetName).ToArray()
                )
            );

            return ValueTask.FromResult(result);
        }
    }
}
