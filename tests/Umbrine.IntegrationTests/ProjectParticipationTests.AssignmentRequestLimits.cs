using System.Data.Common;
using System.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.IntegrationTests;

public sealed partial class ProjectParticipationTests
{
    private const string OutOfRange = "projects.assignment-request.date-out-of-range";
    private const string TooManyPending = "projects.assignment-request.too-many-pending";

    private static MutableClock MidJune2035() => new(new(2035, 6, 15, 9, 0, 0, TimeSpan.Zero));

    [Fact]
    public async Task AssignmentRequest_DateBeforeEarliestOpenMonth_IsRefused()
    {
        var clock = MidJune2035();
        var setup = await SetupRequesterAsync("Assignment request lower bound", clock);
        await using var scope = RequestServices(setup.Account, setup.Organization, clock);
        var requests = scope.GetRequiredService<IProjectAssignmentRequests>();

        var refused = await Assert.ThrowsAsync<ProjectValidationException>(() =>
            requests.RequestAsync(new(new(2035, 5, 31), "Interviewed a candidate"), Token)
        );
        var ancient = await Assert.ThrowsAsync<ProjectValidationException>(() =>
            requests.RequestAsync(new(new(1, 1, 2), "Interviewed a candidate"), Token)
        );
        var boundary = await requests.RequestAsync(
            new(new(2035, 6, 1), "Interviewed a candidate"),
            Token
        );

        Assert.Equal(OutOfRange, refused.Code);
        Assert.Equal(OutOfRange, ancient.Code);
        Assert.Equal(new DateOnly(2035, 6, 1), boundary.WorkDate);
    }

    [Fact]
    public async Task AssignmentRequest_ClosedMonths_MoveTheEarliestOpenMonth()
    {
        var clock = MidJune2035();
        var setup = await SetupRequesterAsync("Assignment request closed months", clock);
        await using var scope = RequestServices(setup.Account, setup.Organization, clock);
        var person = await scope
            .GetRequiredService<IPersonnelDirectory>()
            .FindByUserAsync(setup.Account, Token);
        var requests = scope.GetRequiredService<IProjectAssignmentRequests>();

        // June and July are closed; September is closed too but August stays open between them.
        foreach (var month in new[] { new DateOnly(2035, 6, 1), new(2035, 7, 1), new(2035, 9, 1) })
            await CloseMonthAsync(setup.Organization, person!.Id, setup.Account, month);

        var refused = await Assert.ThrowsAsync<ProjectValidationException>(() =>
            requests.RequestAsync(new(new(2035, 7, 31), "Mentored a new hire"), Token)
        );
        var boundary = await requests.RequestAsync(
            new(new(2035, 8, 1), "Mentored a new hire"),
            Token
        );

        Assert.Equal(OutOfRange, refused.Code);
        Assert.Equal(new DateOnly(2035, 8, 1), boundary.WorkDate);
    }

    [Fact]
    public async Task Unit_RequestInALaterClosedMonth_IsRefused()
    {
        var clock = MidJune2035();
        var setup = await SetupRequesterAsync("Assignment request later closed month", clock);
        await using var scope = RequestServices(setup.Account, setup.Organization, clock);
        var person = await scope
            .GetRequiredService<IPersonnelDirectory>()
            .FindByUserAsync(setup.Account, Token);
        var requests = scope.GetRequiredService<IProjectAssignmentRequests>();
        await CloseMonthAsync(setup.Organization, person!.Id, setup.Account, new(2035, 7, 1));

        var refused = await Assert.ThrowsAsync<ProjectValidationException>(() =>
            requests.RequestAsync(new(new(2035, 7, 20), "Mentored a new hire"), Token)
        );
        var before = await requests.RequestAsync(
            new(new(2035, 6, 20), "Mentored a new hire"),
            Token
        );
        var after = await requests.RequestAsync(new(new(2035, 8, 2), "Mentored a new hire"), Token);

        Assert.Equal(OutOfRange, refused.Code);
        Assert.Equal(new DateOnly(2035, 6, 20), before.WorkDate);
        Assert.Equal(new DateOnly(2035, 8, 2), after.WorkDate);
    }

    [Fact]
    public async Task Unit_AccountLinkedBeforeUtcMonthEnd_StartsInTheOrganizationMonth()
    {
        // 14:00 UTC on 31 May is already 1 June in Auckland, the organization's time zone.
        var linkClock = new MutableClock(new(2035, 5, 31, 14, 0, 0, TimeSpan.Zero));
        var setup = await SetupRequesterAsync("Assignment request organization month", linkClock);
        await using (var administrator = fixture.Services(setup.Account, setup.Organization))
        {
            var access = administrator.GetRequiredService<IOrganizationAccess>();
            var calendar = await access.GetWorkingCalendarAsync(Token);
            await access.SaveWorkingCalendarAsync(
                new("Pacific/Auckland", calendar.WorkingDays.ToArray(), [], calendar.Version),
                Token
            );
        }

        var clock = MidJune2035();
        await using var scope = RequestServices(setup.Account, setup.Organization, clock);
        var requests = scope.GetRequiredService<IProjectAssignmentRequests>();

        var refused = await Assert.ThrowsAsync<ProjectValidationException>(() =>
            requests.RequestAsync(new(new(2035, 5, 31), "Interviewed a candidate"), Token)
        );
        var boundary = await requests.RequestAsync(
            new(new(2035, 6, 1), "Interviewed a candidate"),
            Token
        );

        Assert.Equal(OutOfRange, refused.Code);
        Assert.Equal(new DateOnly(2035, 6, 1), boundary.WorkDate);
    }

    [Fact]
    public async Task AssignmentRequest_DateBeyondNinetyDaysAhead_IsRefused()
    {
        var clock = MidJune2035();
        var setup = await SetupRequesterAsync("Assignment request upper bound", clock);
        await using var scope = RequestServices(setup.Account, setup.Organization, clock);
        var requests = scope.GetRequiredService<IProjectAssignmentRequests>();

        var refused = await Assert.ThrowsAsync<ProjectValidationException>(() =>
            requests.RequestAsync(new(new(2035, 9, 14), "Facilitated a workshop"), Token)
        );
        var farFuture = await Assert.ThrowsAsync<ProjectValidationException>(() =>
            requests.RequestAsync(new(DateOnly.MaxValue, "Facilitated a workshop"), Token)
        );
        var boundary = await requests.RequestAsync(
            new(new(2035, 9, 13), "Facilitated a workshop"),
            Token
        );

        Assert.Equal(OutOfRange, refused.Code);
        Assert.Equal(OutOfRange, farFuture.Code);
        Assert.Equal(new DateOnly(2035, 9, 13), boundary.WorkDate);
    }

    [Fact]
    public async Task Unit_RequestWithinDateBounds_ReadsOnlyTheRequestedMonthClosure()
    {
        var clock = MidJune2035();
        var setup = await SetupRequesterAsync("Assignment request closure read", clock);
        var reads = new MonthClosureReads();
        await using var scope = fixture.Services(
            setup.Account,
            setup.Organization,
            clock: clock,
            configureServices: services =>
            {
                services.AddTimeReportingModule(fixture.ConnectionString);
                services.AddDbContext<TimeReportingDbContext>(options =>
                    options.AddInterceptors(reads)
                );
            }
        );
        var person = await scope
            .GetRequiredService<IPersonnelDirectory>()
            .FindByUserAsync(setup.Account, Token);
        var requests = scope.GetRequiredService<IProjectAssignmentRequests>();

        await Assert.ThrowsAsync<ProjectValidationException>(() =>
            requests.RequestAsync(new(new(2035, 5, 31), "Mentored a new hire"), Token)
        );
        await Assert.ThrowsAsync<ProjectValidationException>(() =>
            requests.RequestAsync(new(new(2035, 9, 14), "Mentored a new hire"), Token)
        );
        await requests.RequestAsync(new(new(2035, 8, 2), "Mentored a new hire"), Token);

        var read = Assert.Single(reads.Commands);
        Assert.Contains("\"PersonId\" =", read.Sql);
        Assert.Contains("\"MonthStart\" =", read.Sql);
        Assert.Contains(person!.Id, read.Parameters);
        Assert.Contains(new DateOnly(2035, 8, 1), read.Parameters);
        Assert.Equal(typeof(bool), read.ResultType);
    }

    private sealed class MonthClosureReads : DbCommandInterceptor
    {
        internal List<(string Sql, object?[] Parameters, Type ResultType)> Commands { get; } = [];

        public override ValueTask<DbDataReader> ReaderExecutedAsync(
            DbCommand command,
            CommandExecutedEventData eventData,
            DbDataReader result,
            CancellationToken cancellationToken = default
        )
        {
            if (
                command.CommandText.Contains(
                    "time_reporting.month_closures",
                    StringComparison.Ordinal
                )
            )
                Commands.Add(
                    (
                        command.CommandText,
                        command
                            .Parameters.Cast<DbParameter>()
                            .Select(parameter => parameter.Value)
                            .ToArray(),
                        result.GetFieldType(0)
                    )
                );

            return ValueTask.FromResult(result);
        }
    }

    [Fact]
    public async Task AssignmentRequest_EleventhPendingForOnePerson_IsRefusedForThatPersonOnly()
    {
        var clock = MidJune2035();
        var setup = await SetupRequesterAsync("Assignment request pending cap", clock);
        await using var scope = RequestServices(setup.Account, setup.Organization, clock);
        var requests = scope.GetRequiredService<IProjectAssignmentRequests>();
        var first = new DateOnly(2035, 6, 16);

        for (var day = 0; day < 10; day++)
            await requests.RequestAsync(new(first.AddDays(day), "Ran a training session"), Token);

        var refused = await Assert.ThrowsAsync<ProjectValidationException>(() =>
            requests.RequestAsync(new(first.AddDays(10), "Ran a training session"), Token)
        );
        var colleague = await AddLinkedMemberAsync(scope, "Morgan Vale");
        await using var colleagueScope = RequestServices(colleague, setup.Organization, clock);
        var colleagueRequest = await colleagueScope
            .GetRequiredService<IProjectAssignmentRequests>()
            .RequestAsync(new(first.AddDays(10), "Joined the interview panel"), Token);

        Assert.Equal(TooManyPending, refused.Code);
        Assert.Equal(AssignmentRequestStatus.Pending, colleagueRequest.Status);
        Assert.Equal(10, (await requests.ListMyPendingAsync(Token)).Count);
    }

    [Fact]
    public async Task Unit_ConcurrentRequestsForDifferentDates_UseOnlyOneRemainingPendingSlot()
    {
        var clock = MidJune2035();
        var setup = await SetupRequesterAsync("Assignment request final slot", clock);
        var firstDate = new DateOnly(2035, 6, 16);
        await using (var seed = RequestServices(setup.Account, setup.Organization, clock))
        {
            var requests = seed.GetRequiredService<IProjectAssignmentRequests>();
            for (var day = 0; day < 9; day++)
                await requests.RequestAsync(
                    new(firstDate.AddDays(day), "Ran a training session"),
                    Token
                );
        }

        var candidates = new[] { firstDate.AddDays(9), firstDate.AddDays(10) };
        await using var first = RequestServices(setup.Account, setup.Organization, clock);
        await using var second = RequestServices(setup.Account, setup.Organization, clock);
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
        acquire.Parameters.AddWithValue("key", $"projects:participation:{setup.Organization:D}");
        await acquire.ExecuteNonQueryAsync(cancellationToken);

        var attempts = new[]
        {
            TryRequestAsync(first, candidates[0], cancellationToken),
            TryRequestAsync(second, candidates[1], cancellationToken),
        };
        string?[] outcomes;
        try
        {
            await WaitForFinalSlotContendersAsync(holder.ProcessID, attempts, cancellationToken);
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

        Assert.Single(outcomes, outcome => outcome is null);
        Assert.Single(outcomes, outcome => outcome == TooManyPending);
        await using var read = RequestServices(setup.Account, setup.Organization, clock);
        var pending = await read.GetRequiredService<IProjectAssignmentRequests>()
            .ListPendingAsync(Token);
        Assert.Equal(10, pending.Count);
        var winner = Assert.Single(pending, item => candidates.Contains(item.WorkDate));
        Assert.Equal(candidates[Array.IndexOf(outcomes, null)], winner.WorkDate);
        Assert.Equal(AssignmentRequestStatus.Pending, winner.Status);
    }

    private async Task WaitForFinalSlotContendersAsync(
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
            "Both pending requests must wait on the Projects participation lock before it is released."
        );
    }

    [Fact]
    public async Task AssignmentRequest_ResolvedRequests_FreePendingSlots()
    {
        var clock = MidJune2035();
        var setup = await SetupRequesterAsync("Assignment request freed slots", clock);
        await using var scope = RequestServices(setup.Account, setup.Organization, clock);
        var requests = scope.GetRequiredService<IProjectAssignmentRequests>();
        var project = await scope
            .GetRequiredService<IProjectCatalogue>()
            .CreateProjectAsync(new("Internal Hiring", null), Token);
        var first = new DateOnly(2035, 6, 16);
        var pending = new List<ProjectAssignmentRequestItem>();
        for (var day = 0; day < 10; day++)
            pending.Add(
                await requests.RequestAsync(
                    new(first.AddDays(day), "Ran a training session"),
                    Token
                )
            );

        async Task AssertFullAsync(int day) =>
            Assert.Equal(
                TooManyPending,
                (
                    await Assert.ThrowsAsync<ProjectValidationException>(() =>
                        requests.RequestAsync(new(first.AddDays(day), "Another session"), Token)
                    )
                ).Code
            );

        await AssertFullAsync(10);
        await requests.WithdrawAsync(pending[0].Id, Token);
        await requests.RequestAsync(new(first.AddDays(10), "After withdrawal"), Token);
        await AssertFullAsync(11);
        await requests.DeclineAsync(pending[1].Id, new("Covered by Hiring"), Token);
        await requests.RequestAsync(new(first.AddDays(11), "After decline"), Token);
        await AssertFullAsync(12);
        await requests.ApproveAsync(pending[2].Id, new(project.Id, "Interview"), Token);
        await requests.RequestAsync(new(first.AddDays(12), "After approval"), Token);
        await AssertFullAsync(13);
    }

    [Fact]
    public async Task AssignmentRequest_ConfiguredLimits_AreEnforced()
    {
        var clock = MidJune2035();
        var setup = await SetupRequesterAsync("Assignment request configured limits", clock);
        await using var scope = fixture.Services(
            setup.Account,
            setup.Organization,
            clock: clock,
            configureServices: services =>
            {
                services.AddTimeReportingModule(fixture.ConnectionString);
                services.Configure<AssignmentRequestLimits>(limits =>
                {
                    limits.MaxDaysAhead = 5;
                    limits.MaxPendingPerPerson = 2;
                });
            }
        );
        var requests = scope.GetRequiredService<IProjectAssignmentRequests>();

        var tooFar = await Assert.ThrowsAsync<ProjectValidationException>(() =>
            requests.RequestAsync(new(new(2035, 6, 21), "Mentored a new hire"), Token)
        );
        await requests.RequestAsync(new(new(2035, 6, 20), "Mentored a new hire"), Token);
        await requests.RequestAsync(new(new(2035, 6, 19), "Mentored a new hire"), Token);
        var third = await Assert.ThrowsAsync<ProjectValidationException>(() =>
            requests.RequestAsync(new(new(2035, 6, 18), "Mentored a new hire"), Token)
        );

        Assert.Equal(OutOfRange, tooFar.Code);
        Assert.Equal(TooManyPending, third.Code);
    }

    [Theory]
    [InlineData(null, null, 90, 10)]
    [InlineData("30", "3", 30, 3)]
    public void AssignmentRequestLimits_HostConfiguration_BindsDocumentedSection(
        string? days,
        string? pending,
        int expectedDays,
        int expectedPending
    )
    {
        using var application = fixture.Application.WithWebHostBuilder(builder =>
        {
            if (days is not null)
                builder.UseSetting("Projects:AssignmentRequestLimits:MaxDaysAhead", days);

            if (pending is not null)
                builder.UseSetting("Projects:AssignmentRequestLimits:MaxPendingPerPerson", pending);
        });

        var limits = application
            .Services.GetRequiredService<IOptions<AssignmentRequestLimits>>()
            .Value;

        Assert.Equal(expectedDays, limits.MaxDaysAhead);
        Assert.Equal(expectedPending, limits.MaxPendingPerPerson);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(90, 0)]
    [InlineData(90, -5)]
    public void AssignmentRequestLimits_NonPositiveValue_FailsValidation(int days, int pending)
    {
        using var services = new ServiceCollection()
            .AddProjectsModule(fixture.ConnectionString)
            .Configure<AssignmentRequestLimits>(limits =>
            {
                limits.MaxDaysAhead = days;
                limits.MaxPendingPerPerson = pending;
            })
            .BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() =>
            services.GetRequiredService<IOptions<AssignmentRequestLimits>>().Value
        );
    }

    private async Task CloseMonthAsync(
        Guid organization,
        Guid person,
        Guid closedBy,
        DateOnly month
    )
    {
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO time_reporting.month_closures (
                "OrganizationId", "PersonId", "MonthStart", "ClosedByUserId", "ClosedAt",
                "ExpectedHours", "ApprovedWorkHours", "AcceptedAbsenceHours",
                "ProvisionalLeaveHours", "AbsenceBasis", "Absences")
            VALUES (@organization, @person, @month, @closedBy, now(), 0, 0, 0, 0, NULL, '[]'::jsonb)
            """,
            connection
        );
        command.Parameters.AddWithValue("organization", organization);
        command.Parameters.AddWithValue("person", person);
        command.Parameters.AddWithValue("month", month);
        command.Parameters.AddWithValue("closedBy", closedBy);
        await command.ExecuteNonQueryAsync(Token);
    }
}
