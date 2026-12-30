using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using Umbrine.Access;
using Umbrine.Access.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class DailyWriteLimitTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task OrganizationChanges_SixthChangeOnTheSameUtcDay_IsRejectedUntilTheNextDay()
    {
        var clock = new MutableClock(new DateTimeOffset(2026, 3, 2, 23, 50, 0, TimeSpan.Zero));
        var user = await fixture.Account(Guid.NewGuid().ToString());
        var foreignOwner = await fixture.Account(Guid.NewGuid().ToString());
        await using var foreignScope = fixture.Services(foreignOwner.Id, null);
        var foreign = await foreignScope
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync($"Foreign {Guid.NewGuid():N}", Token);
        await using var global = fixture.Services(user.Id, null, clock: clock);
        var directory = global.GetRequiredService<IOrganizationAccess>();

        var first = await directory.CreateAsync("Limit first", Token);
        await using var selected = fixture.Services(user.Id, first.Id, clock: clock);
        var access = selected.GetRequiredService<IOrganizationAccess>();
        var renamed = await access.RenameAsync("Limit renamed", first.Version, Token);
        Assert.Equal(renamed, await access.RenameAsync("Limit renamed", renamed.Version, Token));
        await Assert.ThrowsAsync<AccessConflictException>(() =>
            access.RenameAsync("Limit stale", first.Version, Token)
        );
        await Assert.ThrowsAsync<OrganizationSlugUnavailableException>(() =>
            access.ChangeSlugAsync(foreign.Slug, renamed.Version, Token)
        );
        var addressed = await access.ChangeSlugAsync(
            $"limit-{Guid.NewGuid():N}",
            renamed.Version,
            Token
        );
        await directory.CreateDemoAsync("Limit demo", Token);
        await directory.CreateAsync("Limit fifth", Token);

        var rename = await Assert.ThrowsAsync<AccessLimitExceededException>(() =>
            access.RenameAsync("Limit sixth", addressed.Version, Token)
        );
        Assert.Equal("organization.change-limit", rename.Code);
        await Assert.ThrowsAsync<AccessLimitExceededException>(() =>
            access.ChangeSlugAsync($"limit-{Guid.NewGuid():N}", addressed.Version, Token)
        );
        await Assert.ThrowsAsync<AccessLimitExceededException>(() =>
            directory.CreateAsync("Limit rejected", Token)
        );
        Assert.Equal(addressed, await access.GetAsync(Token));
        Assert.Equal(3, (await directory.ListAsync(Token)).Count);
        Assert.Single(await access.GetHistoryAsync(Token), entry =>
            entry.Action == "organization.renamed"
        );

        clock.Advance(TimeSpan.FromMinutes(15));
        var nextDay = await access.RenameAsync("Limit next day", addressed.Version, Token);
        Assert.Equal("Limit next day", nextDay.Name);
    }

    [Fact]
    public async Task OrganizationChanges_ConcurrentCreates_AdmitOnlyTheDailyLimit()
    {
        var user = await fixture.Account(Guid.NewGuid().ToString());
        var outcomes = await Task.WhenAll(
            Enumerable
                .Range(0, 8)
                .Select(async index =>
                {
                    await using var services = fixture.Services(user.Id, null);
                    try
                    {
                        await services
                            .GetRequiredService<IOrganizationAccess>()
                            .CreateAsync($"Concurrent limit {index}", Token);
                        return true;
                    }
                    catch (AccessLimitExceededException)
                    {
                        return false;
                    }
                })
        );

        Assert.Equal(5, outcomes.Count(created => created));
        await using var global = fixture.Services(user.Id, null);
        Assert.Equal(
            5,
            (await global.GetRequiredService<IOrganizationAccess>().ListAsync(Token)).Count
        );
    }

    [Theory]
    [InlineData(null, 5)]
    [InlineData("1000", 1000)]
    public void AccessWriteLimits_HostConfiguration_BindsApprovedDefaultsOrOverride(
        string? configured,
        int expected
    )
    {
        using var application = fixture.Application.WithWebHostBuilder(builder =>
        {
            if (configured is not null)
                builder.UseSetting("Access:WriteLimits:OrganizationChangesPerAccount", configured);
        });

        var limits = application.Services.GetRequiredService<IOptions<AccessWriteLimits>>().Value;

        Assert.Equal(expected, limits.OrganizationChangesPerAccount);
        Assert.Equal(50, limits.InvitationsPerOrganization);
    }

    [Fact]
    public async Task OrganizationChanges_ConfiguredLimit_IsEnforced()
    {
        var user = await fixture.Account(Guid.NewGuid().ToString());
        await using var services = fixture.Services(user.Id, null, configureServices: collection =>
            collection.Configure<AccessWriteLimits>(limits =>
                limits.OrganizationChangesPerAccount = 2
            )
        );
        var access = services.GetRequiredService<IOrganizationAccess>();

        await access.CreateAsync("Configured limit first", Token);
        await access.CreateAsync("Configured limit second", Token);
        var rejected = await Assert.ThrowsAsync<AccessLimitExceededException>(() =>
            access.CreateAsync("Configured limit third", Token)
        );

        Assert.Equal("organization.change-limit", rejected.Code);
    }

    [Fact]
    public void AccessWriteLimits_NonPositiveValue_FailsValidation()
    {
        using var services = new ServiceCollection()
            .AddAccessModule(fixture.ConnectionString)
            .Configure<AccessWriteLimits>(limits => limits.InvitationsPerOrganization = 0)
            .BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() =>
            services.GetRequiredService<IOptions<AccessWriteLimits>>().Value
        );
    }

    [Fact]
    public async Task OrganizationChanges_LimitReachedOverHttp_ReturnsTooManyRequestsProblem()
    {
        using var client = fixture.Client(Guid.NewGuid().ToString());
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        for (var index = 0; index < 5; index++)
            (
                await client.PostAsJsonAsync(
                    "/api/organizations",
                    new { name = $"HTTP limit {index}" },
                    Token
                )
            ).EnsureSuccessStatusCode();

        var rejected = await client.PostAsJsonAsync(
            "/api/organizations",
            new { name = "HTTP limit rejected" },
            Token
        );

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        var problem = await rejected.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal(
            "urn:umbrine:problem:organization.change-limit",
            problem.GetProperty("type").GetString()
        );
        Assert.Equal("organization.change-limit", problem.GetProperty("title").GetString());
    }

    [Fact]
    public async Task Invitations_FiftyFirstOnTheSameUtcDay_IsRejectedWithoutPersistingAnything()
    {
        var (owner, organization) = await OrganizationAsync();
        var (otherOwner, otherOrganization) = await OrganizationAsync();
        await using var admin = fixture.Services(owner, organization.Id);
        var invitations = admin.GetRequiredService<IOrganizationInvitations>();
        var suffix = Guid.NewGuid().ToString("N");
        for (var index = 0; index < 50; index++)
        {
            var created = await invitations.CreateAsync(
                $"daily-{index}-{suffix}@example.test",
                Token
            );
            if (index % 10 == 0)
                await invitations.RevokeAsync(
                    created.Invitation.Id,
                    created.Invitation.Version,
                    Token
                );
        }

        var rejected = await Assert.ThrowsAsync<AccessLimitExceededException>(() =>
            invitations.CreateAsync($"daily-extra-{suffix}@example.test", Token)
        );
        Assert.Equal("invitation.daily-limit", rejected.Code);
        Assert.Equal(50, (await invitations.ListAsync(new(0, 100), Token)).TotalCount);
        Assert.Equal(
            50,
            (await admin.GetRequiredService<IOrganizationAccess>().GetHistoryAsync(Token)).Count(
                entry => entry.Action == "invitation.created"
            )
        );
        Assert.Equal(50, await CountOutboxAsync(organization.Id));

        await using var otherAdmin = fixture.Services(otherOwner, otherOrganization.Id);
        await otherAdmin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync($"daily-extra-{suffix}@example.test", Token);
        Assert.Equal(1, await CountOutboxAsync(otherOrganization.Id));
    }

    [Fact]
    public async Task DailyWriteUsage_CustomerRuntime_CannotDeleteUsage()
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync(Token);
        await using var command = new NpgsqlCommand(
            "DELETE FROM access.daily_write_usage",
            connection
        );
        var error = await Assert.ThrowsAsync<PostgresException>(() =>
            command.ExecuteNonQueryAsync(Token)
        );
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }

    private async Task<(Guid Owner, OrganizationSummary Organization)> OrganizationAsync()
    {
        var owner = (await fixture.Account(Guid.NewGuid().ToString())).Id;
        await using var services = fixture.Services(owner, null);
        return (
            owner,
            await services
                .GetRequiredService<IOrganizationAccess>()
                .CreateAsync($"Invitation limit {Guid.NewGuid():N}", Token)
        );
    }

    private async Task<long> CountOutboxAsync(Guid organizationId)
    {
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var command = new NpgsqlCommand(
            "SELECT count(*) FROM access.outbox_messages WHERE tenant_key = @tenant",
            connection
        );
        command.Parameters.AddWithValue("tenant", organizationId.ToString("D"));
        return (long)(await command.ExecuteScalarAsync(Token))!;
    }

    private sealed class MutableClock(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset current = now;

        public override DateTimeOffset GetUtcNow() => current;

        public void Advance(TimeSpan duration) => current += duration;
    }

    private sealed record Session(string CsrfToken);
}
