using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects;
using Umbrine.Projects.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class ProjectParticipationTests
{
    private const string ExpertDailyLimit = "projects.experts.daily-limit";

    [Fact]
    public async Task Unit_ExpertInvitationsBeyondDailyBudget_AreRefusedUntilTheNextUtcDay()
    {
        var clock = new MutableClock(new(2035, 6, 15, 9, 0, 0, TimeSpan.Zero));
        var budget = await ExpertBudgetSetupAsync("Expert invitation budget", clock, 4);
        var otherBudget = await ExpertBudgetSetupAsync("Other expert invitation budget", clock, 1);

        await using var manager = budget.Services(clock, 3);
        var experts = manager.GetRequiredService<IExpertRequests>();
        var first = await experts.SendAsync(Request(budget.People[0], budget.People[1]), Token);
        await experts.SendAsync(Request(budget.People[2]), Token);

        // Cancelled invitations still count, so cancelling and resending cannot exceed the budget.
        await experts.CancelAsync(first.Id, Token);
        Assert.Equal(
            ExpertDailyLimit,
            (
                await Assert.ThrowsAsync<ProjectLimitExceededException>(() =>
                    experts.SendAsync(Request(budget.People[3]), Token)
                )
            ).Code
        );
        await using (var reader = budget.Services(clock, 3))
            Assert.Equal(
                2,
                (await reader.GetRequiredService<IExpertRequests>().ListAsync(Token)).Count
            );

        // Another organization keeps its own budget.
        await using (var otherManager = otherBudget.Services(clock, 3))
            await otherManager
                .GetRequiredService<IExpertRequests>()
                .SendAsync(Request(otherBudget.People[0]), Token);

        // The budget resets at midnight UTC.
        clock.Now = new(2035, 6, 15, 23, 59, 59, TimeSpan.Zero);
        await Assert.ThrowsAsync<ProjectLimitExceededException>(() =>
            experts.SendAsync(Request(budget.People[3]), Token)
        );
        clock.Now = new(2035, 6, 16, 0, 0, 0, TimeSpan.Zero);
        await using var nextDay = budget.Services(clock, 3);
        var resumed = await nextDay
            .GetRequiredService<IExpertRequests>()
            .SendAsync(Request(budget.People[0], budget.People[1], budget.People[3]), Token);
        Assert.Equal(3, resumed.Invitations.Count);
        await Assert.ThrowsAsync<ProjectLimitExceededException>(() =>
            nextDay
                .GetRequiredService<IExpertRequests>()
                .SendAsync(Request(budget.People[2]), Token)
        );
    }

    [Fact]
    public async Task Unit_SelectingAnInterestedPerson_ConsumesTheDailyInvitationBudget()
    {
        var clock = new MutableClock(new(2035, 6, 15, 9, 0, 0, TimeSpan.Zero));
        var budget = await ExpertBudgetSetupAsync("Expert selection budget", clock, 2);
        await using var manager = budget.Services(clock, 2);
        var opportunity = await manager
            .GetRequiredService<IExpertOpportunities>()
            .PublishAsync(
                new(
                    "Cluster discovery",
                    "Prepare a discovery conversation",
                    new(2035, 6, 20),
                    new(2035, 6, 22),
                    new(2035, 6, 18),
                    ExpertOpportunityAudience.Organization,
                    []
                ),
                Token
            );
        foreach (var user in budget.Users)
        {
            await using var employee = fixture.Services(user, budget.Organization, clock: clock);
            await employee
                .GetRequiredService<IExpertOpportunities>()
                .ExpressInterestAsync(opportunity.Id, new(null), Token);
        }

        await using var selector = budget.Services(clock, 2);
        var opportunities = selector.GetRequiredService<IExpertOpportunities>();
        var interests = (
            await selector
                .GetRequiredService<IExpertRequests>()
                .GetRequestAsync(opportunity.Id, Token)
        )
            .Opportunity!
            .Responses;
        await selector
            .GetRequiredService<IExpertRequests>()
            .SendAsync(Request(budget.People[0]), Token);
        await opportunities.SelectAsync(opportunity.Id, interests[0].Id, Token);

        Assert.Equal(
            ExpertDailyLimit,
            (
                await Assert.ThrowsAsync<ProjectLimitExceededException>(() =>
                    opportunities.SelectAsync(opportunity.Id, interests[1].Id, Token)
                )
            ).Code
        );
        await using var reader = budget.Services(clock, 2);
        var detail = await reader
            .GetRequiredService<IExpertRequests>()
            .GetRequestAsync(opportunity.Id, Token);
        Assert.Single(detail.Invitations);
    }

    [Fact]
    public async Task Unit_ConcurrentExpertSends_CannotExceedTheDailyInvitationBudget()
    {
        var clock = new MutableClock(new(2035, 6, 15, 9, 0, 0, TimeSpan.Zero));
        var budget = await ExpertBudgetSetupAsync("Expert invitation final slots", clock, 4);
        await using (var seed = budget.Services(clock, 3))
            await seed.GetRequiredService<IExpertRequests>()
                .SendAsync(Request(budget.People[0]), Token);

        await using var first = budget.Services(clock, 3);
        await using var second = budget.Services(clock, 3);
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
        acquire.Parameters.AddWithValue("key", $"projects:participation:{budget.Organization:D}");
        await acquire.ExecuteNonQueryAsync(cancellationToken);

        var attempts = new[]
        {
            TrySendAsync(first, [budget.People[1], budget.People[2]], cancellationToken),
            TrySendAsync(second, [budget.People[2], budget.People[3]], cancellationToken),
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
        Assert.Single(outcomes, outcome => outcome == ExpertDailyLimit);
        await using var reader = budget.Services(clock, 3);
        var requests = reader.GetRequiredService<IExpertRequests>();
        var sent = 0;
        foreach (var item in await requests.ListAsync(Token))
            sent += (await requests.GetRequestAsync(item.Id, Token)).Invitations.Count;

        Assert.Equal(3, sent);

        static async Task<string?> TrySendAsync(
            IServiceProvider services,
            Guid[] people,
            CancellationToken cancellationToken
        )
        {
            try
            {
                await services
                    .GetRequiredService<IExpertRequests>()
                    .SendAsync(Request(people), cancellationToken);
                return null;
            }
            catch (ProjectLimitExceededException limit)
            {
                return limit.Code;
            }
        }
    }

    [Fact]
    public async Task Unit_ExpertSendOverDailyBudget_ReturnsTooManyRequestsWithCode()
    {
        var clock = new MutableClock(DateTimeOffset.UtcNow);
        var budget = await ExpertBudgetSetupAsync("Expert invitation budget HTTP", clock, 2);
        await using var application = fixture.Application.WithWebHostBuilder(builder =>
            builder.UseSetting("Projects:ExpertRequestLimits:InvitationsPerOrganizationPerDay", "1")
        );
        using var client = application.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
            }
        );
        client.DefaultRequestHeaders.Add("Test-Subject", budget.Subject);
        var session = (await client.GetFromJsonAsync<ExpertBudgetSession>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        using var response = await client.PostAsJsonAsync(
            $"/api/organizations/{budget.Slug}/projects/expert-requests",
            Request(budget.People[0], budget.People[1]) with
            {
                StartsOn = today.AddDays(7),
                EndsOn = today.AddDays(8),
            },
            Token
        );

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Contains(ExpertDailyLimit, await response.Content.ReadAsStringAsync(Token));
    }

    [Theory]
    [InlineData(null, 100)]
    [InlineData("25", 25)]
    public void ExpertRequestLimits_HostConfiguration_BindsDocumentedSection(
        string? invitations,
        int expected
    )
    {
        using var application = fixture.Application.WithWebHostBuilder(builder =>
        {
            if (invitations is not null)
                builder.UseSetting(
                    "Projects:ExpertRequestLimits:InvitationsPerOrganizationPerDay",
                    invitations
                );
        });

        Assert.Equal(
            expected,
            application
                .Services.GetRequiredService<IOptions<ExpertRequestLimits>>()
                .Value.InvitationsPerOrganizationPerDay
        );
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ExpertRequestLimits_NonPositiveValue_FailsValidation(int invitations)
    {
        using var services = new ServiceCollection()
            .AddProjectsModule(fixture.ConnectionString)
            .Configure<ExpertRequestLimits>(limits =>
                limits.InvitationsPerOrganizationPerDay = invitations
            )
            .BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() =>
            services.GetRequiredService<IOptions<ExpertRequestLimits>>().Value
        );
    }

    private static SendExpertRequest Request(params Guid[] people) =>
        new(
            "Pre-sales discovery call",
            "Join a bare-metal Kubernetes discovery call.",
            new(2035, 6, 20),
            new(2035, 6, 22),
            people
        );

    private async Task<ExpertBudget> ExpertBudgetSetupAsync(
        string organizationName,
        TimeProvider clock,
        int people
    )
    {
        var subject = Guid.NewGuid().ToString();
        var account = await fixture.Account(subject);
        await using var global = fixture.Services(account.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync(organizationName, Token);
        await using var scope = fixture.Services(account.Id, organization.Id, clock: clock);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                ProjectPermissions.ManageExpertRequests,
                PersonnelPermissions.Manage,
                PersonnelPermissions.LinkAccounts,
            }
        )
            await grants.ChangeAsync(account.Id, new(permission, true, 0), Token);

        var users = new List<Guid>();
        for (var index = 0; index < people; index++)
            users.Add(await AddLinkedMemberAsync(scope, $"Expert {index + 1}"));

        var directory = scope.GetRequiredService<IPersonnelDirectory>();
        var ids = new List<Guid>();
        foreach (var user in users)
            ids.Add((await directory.FindByUserAsync(user, Token))!.Id);

        return new(fixture, subject, account.Id, organization.Id, organization.Slug, users, ids);
    }

    private sealed record ExpertBudgetSession(string CsrfToken);

    private sealed record ExpertBudget(
        FoundationFixture Fixture,
        string Subject,
        Guid Owner,
        Guid Organization,
        string Slug,
        IReadOnlyList<Guid> Users,
        IReadOnlyList<Guid> People
    )
    {
        internal ServiceProvider Services(TimeProvider clock, int invitationsPerDay) =>
            Fixture.Services(Owner, Organization, clock: clock, configureServices: services =>
                services.Configure<ExpertRequestLimits>(limits =>
                    limits.InvitationsPerOrganizationPerDay = invitationsPerDay
                )
            );
    }
}
