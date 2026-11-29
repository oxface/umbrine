using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Inference.Allowance;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class OperatorAllowanceTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static HttpClient Client(
        OperatorApplication app,
        string? roles = "umbrine.operations,umbrine.allowances.manage",
        string issuer = "https://workforce.test",
        string subject = "staff-reviewer"
    )
    {
        var client = app.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
            }
        );
        if (roles is not null)
        {
            client.DefaultRequestHeaders.Add("Test-Subject", subject);
            client.DefaultRequestHeaders.Add("Test-Issuer", issuer);
            client.DefaultRequestHeaders.Add("Test-Roles", roles);
        }

        return client;
    }

    private static async Task AuthenticateCsrf(HttpClient client)
    {
        var session = await client.GetFromJsonAsync<StaffSession>("/api/session", Token);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session!.CsrfToken);
    }

    private sealed record StaffSession(
        string Id,
        string Name,
        bool CanManageAllowances,
        string CsrfToken
    );

    [Fact]
    public async Task StaffSession_SameNameDifferentSubject_ReturnsDistinctStableIdentifiers()
    {
        await using var app = new OperatorApplication(fixture.OperatorConnectionString);
        using var first = Client(app, subject: "staff-one");
        using var second = Client(app, subject: "staff-two");
        first.DefaultRequestHeaders.Add("Test-Name", "Same staff name");
        second.DefaultRequestHeaders.Add("Test-Name", "Same staff name");
        var initial = (await first.GetFromJsonAsync<StaffSession>("/api/session", Token))!;
        var refreshed = (await first.GetFromJsonAsync<StaffSession>("/api/session", Token))!;
        var other = (await second.GetFromJsonAsync<StaffSession>("/api/session", Token))!;
        Assert.Equal(initial.Name, other.Name);
        Assert.Equal(initial.Id, refreshed.Id);
        Assert.NotEqual(initial.Id, other.Id);
    }

    [Fact]
    public async Task OperatorAuthorization_CustomerIssuerAndMissingStaffRole_AreRefused()
    {
        await using var app = new OperatorApplication(fixture.OperatorConnectionString);
        using var anonymous = Client(app, null);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await anonymous.GetAsync("/api/operations/installation", Token)).StatusCode
        );
        using var customer = Client(app, issuer: "https://identity.test");
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await customer.GetAsync("/api/session", Token)).StatusCode
        );
        using var outsider = Client(app, "umbrine.allowances.manage");
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await outsider.GetAsync("/api/session", Token)).StatusCode
        );
        using var reader = Client(app, "umbrine.operations");
        Assert.Equal(
            HttpStatusCode.OK,
            (await reader.GetAsync("/api/operations/installation", Token)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await reader.PutAsJsonAsync(
                    "/api/operations/installation",
                    new ChangeAllowance(1, 1, 0, "forbidden"),
                    Token
                )
            ).StatusCode
        );
    }

    [Fact]
    public async Task AllowanceAdministration_GrantConflictRevoke_PreservesUsageAndAuditsAcceptedChanges()
    {
        var account = await fixture.Account($"workforce-owner-{Guid.NewGuid():N}");
        await using var customerServices = fixture.Services(account.Id, null);
        var organization = await customerServices
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Workforce allowance test", Token);
        await using var app = new OperatorApplication(fixture.OperatorConnectionString);
        using var staff = Client(app);
        var url = $"/api/operations/organizations/{organization.Slug}/allowance";
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await staff.PutAsJsonAsync(
                    url,
                    new ChangeAllowance(2, 1000, 0, "missing csrf"),
                    Token
                )
            ).StatusCode
        );
        await AuthenticateCsrf(staff);
        var grant = await staff.PutAsJsonAsync(
            url,
            new ChangeAllowance(2, 1000, 0, "Trial approved"),
            Token
        );
        grant.EnsureSuccessStatusCode();
        var policy = await grant.Content.ReadFromJsonAsync<AllowanceOverview>(Token);
        Assert.Equal(1, policy!.Policy.Version);

        await using var reservationDb = new InferenceUsageDbContext(
            new DbContextOptionsBuilder<InferenceUsageDbContext>()
                .UseNpgsql(fixture.ConnectionString)
                .Options
        );
        var reservations = new InferenceAllowance(reservationDb, TimeProvider.System);
        await reservations.ReserveAsync(organization.Id, 125, Token);
        var conflict = await staff.PutAsJsonAsync(
            url,
            new ChangeAllowance(3, 2000, 0, "Stale edit"),
            Token
        );
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Equal(
            HttpStatusCode.UnprocessableEntity,
            (
                await staff.PutAsJsonAsync(url, new ChangeAllowance(3, 2000, 1, " "), Token)
            ).StatusCode
        );
        var revoke = await staff.PutAsJsonAsync(
            url,
            new ChangeAllowance(0, 0, 1, "Trial ended"),
            Token
        );
        revoke.EnsureSuccessStatusCode();
        var result = await revoke.Content.ReadFromJsonAsync<AllowanceOverview>(Token);
        Assert.Equal(2, result!.Policy.Version);
        Assert.Equal(1, result.Usage.Calls);
        Assert.Equal(125, result.Usage.ReservedTokens);
        await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
            reservations.ReserveAsync(organization.Id, 1, Token)
        );
        var history = await staff.GetFromJsonAsync<PagedResult<AllowanceHistoryEntry>>(
            $"{url}/history",
            Token
        );
        Assert.Equal(2, history!.TotalCount);
        Assert.Equal("Trial ended", history.Items[0].Details!.Reason);
        Assert.Equal("https://workforce.test", history.Items[0].Details!.Issuer);
        Assert.Equal("staff-reviewer", history.Items[0].Details!.Subject);
        Assert.Equal(1, history.Items[0].Details!.Before.Version);
        Assert.Equal(2, history.Items[0].Details!.After.Version);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (
                await staff.GetAsync(
                    "/api/operations/organizations/missing-organization/allowance",
                    Token
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await staff.GetAsync("/api/organizations", Token)).StatusCode
        );
    }

    [Fact]
    public async Task AllowanceAdministration_CompetingEdits_CommitOneVersionAndHistoryEntry()
    {
        var account = await fixture.Account($"staff-race-{Guid.NewGuid():N}");
        await using var customerServices = fixture.Services(account.Id, null);
        var organization = await customerServices
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Allowance concurrency", Token);
        await using var app = new OperatorApplication(fixture.OperatorConnectionString);
        using var staff = Client(app);
        await AuthenticateCsrf(staff);
        var url = $"/api/operations/organizations/{organization.Slug}/allowance";
        var responses = await Task.WhenAll(
            staff.PutAsJsonAsync(url, new ChangeAllowance(10, 1000, 0, "First reviewer"), Token),
            staff.PutAsJsonAsync(url, new ChangeAllowance(20, 2000, 0, "Second reviewer"), Token)
        );
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
        var history = await staff.GetFromJsonAsync<PagedResult<AllowanceHistoryEntry>>(
            $"{url}/history",
            Token
        );
        Assert.Equal(1, history!.TotalCount);
        Assert.Equal(1, history.Items[0].Details!.After.Version);
        foreach (var response in responses)
            response.Dispose();
    }

    [Fact]
    public async Task OperationsDirectory_SearchAndPaging_ReturnOnlySafeMatchingOrganizations()
    {
        var name = $"Staff directory {Guid.NewGuid():N} %_";
        var account = await fixture.Account($"staff-directory-{Guid.NewGuid():N}");
        await using var services = fixture.Services(account.Id, null);
        var organization = await services
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync(name, Token);
        await using var app = new OperatorApplication(fixture.OperatorConnectionString);
        using var staff = Client(app, "umbrine.operations");
        var result = await staff.GetFromJsonAsync<PagedResult<OperationsOrganization>>(
            $"/api/operations/organizations?search={Uri.EscapeDataString(name)}&pageIndex=0&pageSize=1",
            Token
        );
        Assert.Equal(1, result!.TotalCount);
        Assert.Equal(organization.Id, Assert.Single(result.Items).Id);
        var details = await staff.GetFromJsonAsync<OperationsOrganization>(
            $"/api/operations/organizations/{organization.Slug}",
            Token
        );
        Assert.Equal(name, details!.Name);
        Assert.Equal(
            HttpStatusCode.UnprocessableEntity,
            (await staff.GetAsync("/api/operations/organizations?pageIndex=-1", Token)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.UnprocessableEntity,
            (
                await staff.GetAsync(
                    $"/api/operations/organizations?search={new string('x', 201)}",
                    Token
                )
            ).StatusCode
        );
    }

    [Fact]
    public async Task OperatorDatabaseLogin_PrivateContentUsageAndHistoryChanges_AreForbidden()
    {
        await using var connection = new NpgsqlConnection(fixture.OperatorConnectionString);
        await connection.OpenAsync(Token);
        foreach (
            var sql in new[]
            {
                "SELECT * FROM access.accounts",
                "SELECT * FROM access.memberships",
                "SELECT * FROM access.history",
                "UPDATE access.organizations SET \"Name\" = 'changed'",
                "DELETE FROM access.organization_availability_history",
                "UPDATE access.organization_availability_history SET action = 'hidden'",
                "SELECT * FROM personnel.people",
                "SELECT * FROM hiring.criteria",
                "SELECT * FROM hiring.criterion_conversations",
                "UPDATE inference.usage SET \"Calls\" = 0",
                "DELETE FROM inference.history",
                "UPDATE inference.history SET action = 'hidden'",
            }
        )
        {
            var error = await Assert.ThrowsAsync<PostgresException>(async () =>
            {
                await using var command = new NpgsqlCommand(sql, connection);
                await command.ExecuteNonQueryAsync(Token);
            });
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
        }
    }
}
