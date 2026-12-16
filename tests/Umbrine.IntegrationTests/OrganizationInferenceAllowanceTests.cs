using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class OrganizationInferenceAllowanceTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CustomerAllowance_MemberReadAndAdministratorOptOut_PreservesStaffGrantAndReservedUsage()
    {
        var subject = Guid.NewGuid().ToString();
        var memberSubject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(subject);
        var member = await fixture.Account(memberSubject);
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Customer inference controls", Token);
        await using var scope = fixture.Services(owner.Id, organization.Id);
        var email = $"{Guid.NewGuid():N}@example.test";
        var invitation = await scope
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, Token);
        await using var recipient = fixture.Services(member.Id, null, email);
        await recipient
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invitation.Token, Token);

        await using var app = fixture.Application.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
                services.AddSingleton<IInferenceChatClients>(fixture.InferenceClients)
            )
        );
        using var customer = Client(app, subject);
        using var reader = Client(app, memberSubject);
        using var outsider = Client(app, Guid.NewGuid().ToString());
        var path = $"/api/organizations/{organization.Slug}/inference-allowance";
        var initial = await ReadAsync(customer, path);
        Assert.True(initial.IsEnabled);
        Assert.True(initial.CanManage);
        Assert.False(initial.IsAvailable);
        Assert.Equal(0, initial.Version);
        Assert.Equal(0, initial.MonthlyTokenCredits);
        Assert.Equal(0, initial.RemainingTokenCredits);
        Assert.False((await ReadAsync(reader, path)).CanManage);
        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.GetAsync(path, Token)).StatusCode);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await customer.PutAsJsonAsync(
                    path,
                    new ChangeOrganizationInferenceSetting(false, 0, "Opt out"),
                    Token
                )
            ).StatusCode
        );
        await SetCsrfAsync(customer);
        await SetCsrfAsync(reader);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await reader.PutAsJsonAsync(
                    path,
                    new ChangeOrganizationInferenceSetting(false, 0, "Not administrator"),
                    Token
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.UnprocessableEntity,
            (
                await customer.PutAsJsonAsync(
                    path,
                    new ChangeOrganizationInferenceSetting(false, 0, " "),
                    Token
                )
            ).StatusCode
        );

        await fixture.SetInferenceLimit(organization.Id.ToString("D"), 10, 100000);
        await using var db = Context();
        var admission = new InferenceAllowance(db, TimeProvider.System);
        await admission.ReserveAsync(organization.Id, 8000, Token);
        var funded = await ReadAsync(customer, path);
        Assert.True(funded.IsAvailable);
        Assert.Equal(10, funded.MonthlyCalls);
        Assert.Equal(9, funded.RemainingCalls);
        Assert.Equal(100000, funded.MonthlyTokenCredits);
        Assert.Equal(8000, funded.ReservedTokenCredits);
        Assert.Equal(92000, funded.RemainingTokenCredits);
        using var unavailableProvider = fixture.Client(subject);
        Assert.False((await ReadAsync(unavailableProvider, path)).IsAvailable);

        using var disabledResponse = await customer.PutAsJsonAsync(
            path,
            new ChangeOrganizationInferenceSetting(false, 0, "Customer opted out"),
            Token
        );
        disabledResponse.EnsureSuccessStatusCode();
        var disabled = (
            await disabledResponse.Content.ReadFromJsonAsync<OrganizationInferenceAllowanceOverview>(
                Token
            )
        )!;
        Assert.False(disabled.IsEnabled);
        Assert.False(disabled.IsAvailable);
        Assert.Equal(1, disabled.Version);
        Assert.Equal(funded.MonthlyTokenCredits, disabled.MonthlyTokenCredits);
        Assert.Equal(funded.ReservedTokenCredits, disabled.ReservedTokenCredits);
        Assert.False(await admission.IsConfiguredAsync(organization.Id, Token));
        var refusal = await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
            admission.ReserveAsync(organization.Id, 1, Token)
        );
        Assert.Equal("inference.organization-disabled", refusal.Code);
        Assert.Equal(
            disabled.RemainingTokenCredits,
            (await ReadAsync(reader, path)).RemainingTokenCredits
        );
        Assert.Equal(
            HttpStatusCode.Conflict,
            (
                await customer.PutAsJsonAsync(
                    path,
                    new ChangeOrganizationInferenceSetting(true, 0, "Stale edit"),
                    Token
                )
            ).StatusCode
        );

        using var enabledResponse = await customer.PutAsJsonAsync(
            path,
            new ChangeOrganizationInferenceSetting(true, 1, "Customer enabled assistance"),
            Token
        );
        enabledResponse.EnsureSuccessStatusCode();
        Assert.True(await admission.IsConfiguredAsync(organization.Id, Token));
        await admission.ReserveAsync(organization.Id, 1000, Token);
        var enabled = await ReadAsync(customer, path);
        Assert.Equal(2, enabled.Version);
        Assert.Equal(9000, enabled.ReservedTokenCredits);

        // Both accepted preference changes record customer attribution; rejected/stale edits do not.
        await using var auditDb = new InferenceUsageDbContext(
            new DbContextOptionsBuilder<InferenceUsageDbContext>()
                .UseNpgsql(fixture.SetupConnectionString)
                .Options
        );
        var history = await auditDb
            .Database.SqlQuery<SettingAudit>(
                $"SELECT actor_key AS \"ActorKey\", tenant_key AS \"TenantKey\", details->>'Reason' AS \"Reason\" FROM inference.organization_setting_history WHERE action = 'organization.inference-setting-changed' AND tenant_key = {organization.Id.ToString("D")}"
            )
            .ToArrayAsync(Token);
        Assert.Equal(2, history.Length);
        Assert.All(history, item =>
        {
            Assert.Equal(owner.Id.ToString("D"), item.ActorKey);
            Assert.Equal(organization.Id.ToString("D"), item.TenantKey);
        });
        Assert.Contains(history, item => item.Reason == "Customer opted out");
        Assert.Contains(history, item => item.Reason == "Customer enabled assistance");
    }

    [Theory]
    [InlineData("SELECT * FROM inference.allowance_history LIMIT 0")]
    [InlineData(
        """
        INSERT INTO inference.allowance_history (id, occurred_at, actor_kind, source, action,
            subject_type, subject_key, outcome, schema_version, details)
        VALUES (gen_random_uuid(), now(), 1, 'inference', 'allowance.changed',
            'allowance-policy', 'installation', 'accepted', 1, '{}')
        """
    )]
    [InlineData("UPDATE inference.allowance_history SET action = 'hidden' WHERE false")]
    [InlineData("DELETE FROM inference.allowance_history WHERE false")]
    [InlineData("SELECT * FROM inference.organization_setting_history LIMIT 0")]
    [InlineData("UPDATE inference.organization_setting_history SET action = 'hidden' WHERE false")]
    [InlineData("DELETE FROM inference.organization_setting_history WHERE false")]
    public async Task CustomerAllowance_CustomerLogin_CannotReadOrWriteWorkforceHistory(string sql)
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync(Token);
        await using var command = new NpgsqlCommand(sql, connection);
        var error = await Assert.ThrowsAsync<PostgresException>(() =>
            command.ExecuteNonQueryAsync(Token)
        );
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }

    [Fact]
    public async Task CustomerAllowance_UnfundedReenable_CannotCreateGrant()
    {
        var subject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(subject);
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Unfunded inference", Token);
        using var customer = fixture.Client(subject);
        await SetCsrfAsync(customer);
        var path = $"/api/organizations/{organization.Slug}/inference-allowance";
        using var disable = await customer.PutAsJsonAsync(
            path,
            new ChangeOrganizationInferenceSetting(false, 0, "Off"),
            Token
        );
        disable.EnsureSuccessStatusCode();
        using var enable = await customer.PutAsJsonAsync(
            path,
            new ChangeOrganizationInferenceSetting(true, 1, "On"),
            Token
        );
        enable.EnsureSuccessStatusCode();
        var overview = await ReadAsync(customer, path);
        Assert.True(overview.IsEnabled);
        Assert.False(overview.IsAvailable);
        Assert.Equal(0, overview.MonthlyTokenCredits);
        await using var db = Context();
        Assert.False(
            await new InferenceAllowance(db, TimeProvider.System).IsConfiguredAsync(
                organization.Id,
                Token
            )
        );
        var error = await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
            new InferenceAllowance(db, TimeProvider.System).ReserveAsync(organization.Id, 1, Token)
        );
        Assert.Equal("inference.allowance-unconfigured", error.Code);
    }

    [Fact]
    public async Task CustomerAllowance_OrganizationSettings_OperatorCannotChangeCustomerPreference()
    {
        await using var connection = new NpgsqlConnection(fixture.OperatorConnectionString);
        await connection.OpenAsync(Token);
        await using var command = new NpgsqlCommand(
            "UPDATE inference.organization_settings SET \"IsEnabled\" = true",
            connection
        );
        var error = await Assert.ThrowsAsync<PostgresException>(() =>
            command.ExecuteNonQueryAsync(Token)
        );
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }

    [Fact]
    public async Task CustomerAllowance_ConcurrentPreferenceChanges_OnlyOneExpectedVersionSucceeds()
    {
        var subject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(subject);
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Concurrent inference preference", Token);
        using var customer = fixture.Client(subject);
        await SetCsrfAsync(customer);
        var path = $"/api/organizations/{organization.Slug}/inference-allowance";
        var responses = await Task.WhenAll(
            customer.PutAsJsonAsync(
                path,
                new ChangeOrganizationInferenceSetting(false, 0, "First editor"),
                Token
            ),
            customer.PutAsJsonAsync(
                path,
                new ChangeOrganizationInferenceSetting(false, 0, "Second editor"),
                Token
            )
        );
        try
        {
            Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
            Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
            var current = await ReadAsync(customer, path);
            Assert.False(current.IsEnabled);
            Assert.Equal(1, current.Version);
        }
        finally
        {
            foreach (var response in responses)
                response.Dispose();
        }
    }

    private InferenceUsageDbContext Context() =>
        new(
            new DbContextOptionsBuilder<InferenceUsageDbContext>()
                .UseNpgsql(fixture.ConnectionString)
                .Options
        );

    private static HttpClient Client(WebApplicationFactory<Program> app, string subject)
    {
        var client = app.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
            }
        );
        client.DefaultRequestHeaders.Add("Test-Subject", subject);
        return client;
    }

    private static async Task SetCsrfAsync(HttpClient client)
    {
        var session = await client.GetFromJsonAsync<CustomerSession>("/api/session", Token);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session!.CsrfToken);
    }

    private static async Task<OrganizationInferenceAllowanceOverview> ReadAsync(
        HttpClient client,
        string path
    ) => (await client.GetFromJsonAsync<OrganizationInferenceAllowanceOverview>(path, Token))!;

    private sealed record CustomerSession(string CsrfToken);

    private sealed record SettingAudit(string ActorKey, string TenantKey, string Reason);
}
