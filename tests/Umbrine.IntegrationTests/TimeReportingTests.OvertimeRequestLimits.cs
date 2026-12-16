using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class TimeReportingTests
{
    private const string TooManyPendingAdvance = "time-reporting.overtime.too-many-pending";
    private const string OvertimeLimitSetting =
        "TimeReporting:OvertimeRequestLimits:MaxPendingAdvancePerPerson";

    [Fact]
    public async Task AdvanceOvertime_EleventhPendingRequestForOnePerson_IsRefusedForThatPersonOnly()
    {
        await using var setup = await SetupAdvanceOvertimeAsync("Advance overtime pending cap");

        for (var index = 0; index < 10; index++)
            await setup.RequestAsync(setup.Requester, Guid.NewGuid(), $"Planned window {index}.");

        using var refused = await setup.PutAsync(
            setup.Requester,
            Guid.NewGuid(),
            "One too many.",
            Token
        );
        var colleague = await setup.RequestAsync(
            setup.Colleague,
            Guid.NewGuid(),
            "Colleague's window."
        );

        await AssertProblemAsync(
            refused,
            HttpStatusCode.UnprocessableEntity,
            TooManyPendingAdvance
        );
        Assert.Equal(OvertimeStatus.Pending, colleague.Status);
        Assert.Equal(10, await setup.CountPendingAsync(setup.Requester));
        Assert.Single((await setup.ReadWeekAsync(setup.Colleague)).Requests, request =>
            request.Status == OvertimeStatus.Pending
        );
    }

    [Fact]
    public async Task AdvanceOvertime_RetryAtTheCapAndDecisions_ReturnStoredRequestAndFreeSlots()
    {
        await using var setup = await SetupAdvanceOvertimeAsync("Advance overtime freed slots");
        var ids = Enumerable.Range(0, 10).Select(_ => Guid.NewGuid()).ToArray();
        var stored = new List<ReportedOvertimeRequest>();
        foreach (var (id, index) in ids.Select((id, index) => (id, index)))
            stored.Add(await setup.RequestAsync(setup.Requester, id, $"Planned window {index}."));

        var retried = await setup.RequestAsync(setup.Requester, ids[^1], "Planned window 9.");
        using var changedRetry = await setup.PutAsync(
            setup.Requester,
            ids[^1],
            "Changed text.",
            Token
        );
        using var full = await setup.PutAsync(
            setup.Requester,
            Guid.NewGuid(),
            "Over the cap.",
            Token
        );

        Assert.Equal(stored[^1], retried);
        Assert.Equal(HttpStatusCode.Conflict, changedRetry.StatusCode);
        await AssertProblemAsync(full, HttpStatusCode.UnprocessableEntity, TooManyPendingAdvance);
        Assert.Equal(10, await setup.CountPendingAsync(setup.Requester));

        await setup.DecideAsync(stored[0], new(OvertimeStatus.Approved, stored[0].Version));
        await setup.RequestAsync(setup.Requester, Guid.NewGuid(), "After approval.");
        using var fullAfterApproval = await setup.PutAsync(
            setup.Requester,
            Guid.NewGuid(),
            "Still over the cap.",
            Token
        );
        await AssertProblemAsync(
            fullAfterApproval,
            HttpStatusCode.UnprocessableEntity,
            TooManyPendingAdvance
        );

        await setup.DecideAsync(
            stored[1],
            new(OvertimeStatus.Refused, stored[1].Version, "Schedule changed.")
        );
        await setup.RequestAsync(setup.Requester, Guid.NewGuid(), "After refusal.");
        using var fullAfterRefusal = await setup.PutAsync(
            setup.Requester,
            Guid.NewGuid(),
            "Over the cap again.",
            Token
        );
        await AssertProblemAsync(
            fullAfterRefusal,
            HttpStatusCode.UnprocessableEntity,
            TooManyPendingAdvance
        );
        Assert.Equal(10, await setup.CountPendingAsync(setup.Requester));
    }

    [Fact]
    public async Task AdvanceOvertime_ConcurrentRequestsForTheFinalSlot_AcceptOnlyOne()
    {
        await using var setup = await SetupAdvanceOvertimeAsync("Advance overtime final slot");
        for (var index = 0; index < 9; index++)
            await setup.RequestAsync(setup.Requester, Guid.NewGuid(), $"Planned window {index}.");

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(Token);
        deadline.CancelAfter(TimeSpan.FromSeconds(30));
        var cancellationToken = deadline.Token;
        await using var holder = new NpgsqlConnection(fixture.SetupConnectionString);
        await holder.OpenAsync(cancellationToken);
        await using var transaction = await holder.BeginTransactionAsync(cancellationToken);
        await using var acquire = new NpgsqlCommand(
            "SELECT pg_advisory_xact_lock(hashtextextended(@key, 0))",
            holder,
            transaction
        );
        acquire.Parameters.AddWithValue(
            "key",
            $"time-reporting:{setup.OrganizationId:D}:{setup.RequesterPersonId:D}"
        );
        await acquire.ExecuteNonQueryAsync(cancellationToken);

        var attempts = new[]
        {
            setup.PutAsync(setup.Requester, Guid.NewGuid(), "First contender.", cancellationToken),
            setup.PutAsync(setup.Requester, Guid.NewGuid(), "Second contender.", cancellationToken),
        };
        HttpResponseMessage[] outcomes;
        try
        {
            await WaitForReportingLockContendersAsync(
                holder.ProcessID,
                attempts,
                cancellationToken
            );
        }
        finally
        {
            try
            {
                await transaction.RollbackAsync(CancellationToken.None);
            }
            finally
            {
                outcomes = await Task.WhenAll(attempts);
            }
        }

        try
        {
            Assert.Single(outcomes, outcome => outcome.IsSuccessStatusCode);
            await AssertProblemAsync(
                Assert.Single(outcomes, outcome => !outcome.IsSuccessStatusCode),
                HttpStatusCode.UnprocessableEntity,
                TooManyPendingAdvance
            );
            Assert.Equal(10, await setup.CountPendingAsync(setup.Requester));
        }
        finally
        {
            foreach (var outcome in outcomes)
                outcome.Dispose();
        }
    }

    [Fact]
    public async Task AdvanceOvertime_ConfiguredHostLimit_IsEnforced()
    {
        await using var setup = await SetupAdvanceOvertimeAsync(
            "Advance overtime configured cap",
            builder => builder.UseSetting(OvertimeLimitSetting, "2")
        );

        await setup.RequestAsync(setup.Requester, Guid.NewGuid(), "First window.");
        await setup.RequestAsync(setup.Requester, Guid.NewGuid(), "Second window.");
        using var third = await setup.PutAsync(
            setup.Requester,
            Guid.NewGuid(),
            "Third window.",
            Token
        );

        await AssertProblemAsync(third, HttpStatusCode.UnprocessableEntity, TooManyPendingAdvance);
        Assert.Equal(2, await setup.CountPendingAsync(setup.Requester));
    }

    [Theory]
    [InlineData(null, 10)]
    [InlineData("3", 3)]
    public void OvertimeRequestLimits_HostConfiguration_BindsDocumentedSection(
        string? pending,
        int expected
    )
    {
        using var application = fixture.Application.WithWebHostBuilder(builder =>
        {
            if (pending is not null)
                builder.UseSetting(OvertimeLimitSetting, pending);
        });

        var limits = application.Services.GetRequiredService<IOptions<OvertimeRequestLimits>>();

        Assert.Equal(expected, limits.Value.MaxPendingAdvancePerPerson);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void OvertimeRequestLimits_NonPositiveValue_FailsValidation(int pending)
    {
        using var services = new ServiceCollection()
            .AddTimeReportingModule(fixture.ConnectionString)
            .Configure<OvertimeRequestLimits>(limits => limits.MaxPendingAdvancePerPerson = pending)
            .BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() =>
            services.GetRequiredService<IOptions<OvertimeRequestLimits>>().Value
        );
    }

    private static async Task AssertProblemAsync(
        HttpResponseMessage response,
        HttpStatusCode status,
        string code
    )
    {
        var body = await response.Content.ReadAsStringAsync(Token);
        Assert.True(response.StatusCode == status, $"{response.StatusCode}: {body}");
        Assert.Equal(code, JsonDocument.Parse(body).RootElement.GetProperty("title").GetString());
    }

    private async Task WaitForReportingLockContendersAsync(
        int blocker,
        Task[] attempts,
        CancellationToken cancellationToken
    )
    {
        await using var monitor = new NpgsqlConnection(fixture.SetupConnectionString);
        await monitor.OpenAsync(cancellationToken);
        // Match the held key rather than only its direct blockers: PostgreSQL can queue one waiter behind another.
        await using var query = new NpgsqlCommand(
            """
            SELECT count(*)
            FROM pg_locks AS held
            JOIN pg_locks AS waiter USING (locktype, database, classid, objid, objsubid)
            WHERE held.pid = @blocker AND held.locktype = 'advisory' AND held.granted
                AND NOT waiter.granted
            """,
            monitor
        );
        query.Parameters.AddWithValue("blocker", blocker);
        var wait = Stopwatch.StartNew();
        while (
            wait.Elapsed < TimeSpan.FromSeconds(10) && attempts.All(attempt => !attempt.IsCompleted)
        )
        {
            if (await query.ExecuteScalarAsync(cancellationToken) is 2L)
                return;

            await Task.Delay(TimeSpan.FromMilliseconds(25), cancellationToken);
        }

        Assert.Fail(
            "Both advance requests must wait on the person's reporting lock before it is released."
        );
    }

    private async Task<AdvanceOvertimeSetup> SetupAdvanceOvertimeAsync(
        string name,
        Action<IWebHostBuilder>? configure = null
    )
    {
        var requesterSubject = Guid.NewGuid().ToString();
        var colleagueSubject = Guid.NewGuid().ToString();
        var approverSubject = Guid.NewGuid().ToString();
        var requesterAccount = await fixture.Account(requesterSubject);
        var colleagueAccount = await fixture.Account(colleagueSubject);
        var approverAccount = await fixture.Account(approverSubject);
        await using var global = fixture.Services(requesterAccount.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync(name, Token);
        await using var admission = fixture.Services(requesterAccount.Id, organization.Id);
        var colleagueEmail = await AdmitReviewerAsync(admission, colleagueAccount.Id);
        var approverEmail = await AdmitReviewerAsync(admission, approverAccount.Id);
        var clock = new ReportingTestClock(new(2026, 9, 28, 12, 0, 0, TimeSpan.Zero));
        await using var admin = fixture.Services(
            requesterAccount.Id,
            organization.Id,
            clock: clock
        );
        var requester = await LinkPersonAsync(
            admin,
            requesterAccount.Id,
            requesterAccount.Id,
            "Riley Requester"
        );
        var colleague = await LinkPersonAsync(
            admin,
            requesterAccount.Id,
            colleagueAccount.Id,
            "Casey Colleague"
        );
        var approver = await LinkPersonAsync(
            admin,
            requesterAccount.Id,
            approverAccount.Id,
            "Taylor Approver"
        );
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(
            requesterAccount.Id,
            new(ProjectPermissions.ManageCatalogue, true, 0),
            Token
        );
        await grants.ChangeAsync(
            requesterAccount.Id,
            new(ProjectPermissions.ManageAssignments, true, 0),
            Token
        );

        var workDate = new DateOnly(2026, 9, 29);
        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var project = await catalogue.CreateProjectAsync(new("Atlas", null), Token);
        await catalogue.AddArticleAsync(project.Id, new("Support"), Token);
        var assignments = admin.GetRequiredService<IProjectAssignments>();
        foreach (var person in new[] { requester.Id, colleague.Id })
            await assignments.CreateAssignmentAsync(
                project.Id,
                new(person, "Developer", workDate, null),
                Token
            );

        await catalogue.ConfigureOvertimeApproverAsync(project.Id, new(approver.Id, null), Token);

        var application = fixture.Application.WithWebHostBuilder(builder =>
        {
            configure?.Invoke(builder);
            builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(clock));
        });
        return new(
            application,
            await ClientAsync(application, requesterSubject, null),
            await ClientAsync(application, colleagueSubject, colleagueEmail),
            await ClientAsync(application, approverSubject, approverEmail),
            organization.Id,
            requester.Id,
            $"/api/organizations/{organization.Slug}/time-reporting/overtime",
            project.Id,
            workDate
        );
    }

    private sealed record AdvanceOvertimeSetup(
        WebApplicationFactory<Program> Application,
        HttpClient Requester,
        HttpClient Colleague,
        HttpClient Approver,
        Guid OrganizationId,
        Guid RequesterPersonId,
        string OvertimePath,
        Guid ProjectId,
        DateOnly WorkDate
    ) : IAsyncDisposable
    {
        public Task<HttpResponseMessage> PutAsync(
            HttpClient client,
            Guid requestId,
            string description,
            CancellationToken cancellationToken
        ) =>
            client.PutAsJsonAsync(
                $"{OvertimePath}/advance-requests/{requestId:D}",
                new RequestAdvanceOvertime(ProjectId, WorkDate, 2, description),
                cancellationToken
            );

        public async Task<ReportedOvertimeRequest> RequestAsync(
            HttpClient client,
            Guid requestId,
            string description
        ) =>
            await ReadAsync<ReportedOvertimeRequest>(
                await PutAsync(client, requestId, description, Token)
            );

        public async Task DecideAsync(ReportedOvertimeRequest request, DecideOvertime decision) =>
            Assert.Equal(
                decision.Decision,
                (
                    await ReadAsync<ReportedOvertimeRequest>(
                        await Approver.PostAsJsonAsync(
                            $"{OvertimePath}/requests/{request.Id:D}/decision",
                            decision,
                            Token
                        )
                    )
                ).Status
            );

        public async Task<OvertimeWeek> ReadWeekAsync(HttpClient client) =>
            await ReadAsync<OvertimeWeek>(
                await client.GetAsync($"{OvertimePath}/weeks/{WorkDate:yyyy-MM-dd}", Token)
            );

        public async Task<int> CountPendingAsync(HttpClient client) =>
            (await ReadWeekAsync(client)).Requests.Count(request =>
                request.EntryId is null && request.Status == OvertimeStatus.Pending
            );

        public async ValueTask DisposeAsync()
        {
            Requester.Dispose();
            Colleague.Dispose();
            Approver.Dispose();
            await Application.DisposeAsync();
        }
    }
}
