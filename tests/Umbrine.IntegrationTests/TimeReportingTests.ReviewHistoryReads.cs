using System.Data.Common;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting.Contracts;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.IntegrationTests;

public sealed partial class TimeReportingTests
{
    [Fact]
    public async Task ProjectReviewQueue_EntryWithManyPrivateDraftRevisions_ReadsOnlyReviewerVisibleHistory()
    {
        var employeeSubject = Guid.NewGuid().ToString();
        var reviewerSubject = Guid.NewGuid().ToString();
        var employeeAccount = await fixture.Account(employeeSubject);
        var reviewerAccount = await fixture.Account(reviewerSubject);
        await using var global = fixture.Services(employeeAccount.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Reviewer history reads", Token);
        await using var admission = fixture.Services(employeeAccount.Id, organization.Id);
        var reviewerEmail = await AdmitReviewerAsync(admission, reviewerAccount.Id);
        var clock = new ReportingTestClock(new(2026, 9, 28, 12, 0, 0, TimeSpan.Zero));
        await using var admin = fixture.Services(employeeAccount.Id, organization.Id, clock: clock);
        var employee = await LinkPersonAsync(
            admin,
            employeeAccount.Id,
            employeeAccount.Id,
            "Riley Employee"
        );
        var reviewer = await LinkPersonAsync(
            admin,
            employeeAccount.Id,
            reviewerAccount.Id,
            "Morgan Reviewer"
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

        var month = new DateOnly(2026, 9, 1);
        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var project = await catalogue.CreateProjectAsync(new("Atlas", null), Token);
        var article = await catalogue.AddArticleAsync(project.Id, new("Development"), Token);
        await admin
            .GetRequiredService<IProjectAssignments>()
            .CreateAssignmentAsync(project.Id, new(employee.Id, "Developer", month, null), Token);
        await catalogue.ConfigureTimeReportReviewerAsync(project.Id, new(reviewer.Id, null), Token);

        var reads = new EntryHistoryReads();
        await using var application = fixture.Application.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<TimeProvider>(clock);
                services.ConfigureDbContext<TimeReportingDbContext>(options =>
                    options.AddInterceptors(reads)
                );
            })
        );
        using var employeeClient = await ClientAsync(application, employeeSubject, null);
        using var reviewerClient = await ClientAsync(application, reviewerSubject, reviewerEmail);
        var time = $"/api/organizations/{organization.Slug}/time-reporting";
        var monthPath = $"{time}/months/{month:yyyy-MM-dd}";
        var reviewPath = $"{time}/reviews/{month:yyyy-MM-dd}";

        var plain = await SubmitAsync(new(2026, 9, 7), 0, "Plain submission.");
        var baseline = await ReadQueueAsync();
        var plainReview = Assert.Single(baseline.Queue);
        Assert.True(baseline.HistoryRowsRead > 0, "The interceptor must observe the history read.");

        var revised = await SubmitAsync(new(2026, 9, 8), 50, "Revised submission.");
        var withRevisions = await ReadQueueAsync();

        Assert.Equal(52, revised.Version);
        Assert.Equivalent(
            plainReview,
            Assert.Single(withRevisions.Queue, item => item.Id == plain.Id),
            strict: true
        );
        var revisedReview = Assert.Single(withRevisions.Queue, item => item.Id == revised.Id);
        Assert.Equal(revised.Hours, revisedReview.Hours);
        var submission = Assert.Single(revisedReview.History);
        Assert.Equal(WorkEntryAction.Submitted, submission.Action);
        Assert.Equal(revised.Hours, submission.Hours);
        Assert.Equal("Revised submission.", submission.WorkNote);
        Assert.Equal(
            baseline.HistoryRowsRead + revisedReview.History.Count,
            withRevisions.HistoryRowsRead
        );

        async Task<TimeEntry> SubmitAsync(DateOnly workDate, int revisions, string workNote)
        {
            var draft = await ReadAsync<TimeEntry>(
                await employeeClient.PostAsJsonAsync(
                    $"{monthPath}/entries",
                    new CreateTimeEntry(workDate, project.Id, article.Id, 4, false, workNote),
                    Token
                )
            );
            for (var revision = 1; revision <= revisions; revision++)
                draft = await ReadAsync<TimeEntry>(
                    await employeeClient.PutAsJsonAsync(
                        $"{monthPath}/entries/{draft.Id:D}",
                        new ReviseTimeEntry(
                            workDate,
                            project.Id,
                            article.Id,
                            4 + revision % 2,
                            false,
                            draft.Version
                        ),
                        Token
                    )
                );

            return Assert.Single(
                await ReadAsync<TimeEntry[]>(
                    await employeeClient.PostAsJsonAsync(
                        $"{monthPath}/submit",
                        new TimeEntryBatch([new(draft.Id, draft.Version)]),
                        Token
                    )
                )
            );
        }

        async Task<(TimeEntry[] Queue, int HistoryRowsRead)> ReadQueueAsync()
        {
            reads.Reset();
            var queue = await ReadAsync<TimeEntry[]>(
                await reviewerClient.GetAsync(reviewPath, Token)
            );
            return (queue, reads.RowsRead);
        }
    }

    /// <summary>Counts rows that time-reporting commands touching entry history actually read.</summary>
    private sealed class EntryHistoryReads : DbCommandInterceptor
    {
        private int rowsRead;

        internal int RowsRead => Volatile.Read(ref rowsRead);

        internal void Reset() => Interlocked.Exchange(ref rowsRead, 0);

        public override InterceptionResult DataReaderDisposing(
            DbCommand command,
            DataReaderDisposingEventData eventData,
            InterceptionResult result
        )
        {
            if (command.CommandText.Contains("entry_history", StringComparison.Ordinal))
                Interlocked.Add(ref rowsRead, eventData.ReadCount);

            return result;
        }
    }
}
